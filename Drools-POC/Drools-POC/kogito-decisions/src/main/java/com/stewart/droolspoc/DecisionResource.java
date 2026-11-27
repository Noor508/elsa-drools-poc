package com.stewart.droolspoc;

import io.quarkus.runtime.StartupEvent;
import jakarta.enterprise.context.ApplicationScoped;
import jakarta.enterprise.event.Observes;
import jakarta.ws.rs.*;
import jakarta.ws.rs.core.*;
import org.kie.api.KieServices;
import org.kie.api.builder.*;
import org.kie.api.builder.model.KieModuleModel;
import org.kie.api.io.ResourceType;
import org.kie.api.runtime.KieContainer;
import org.kie.dmn.api.core.*;

import java.io.*;
import java.nio.file.Files;
import java.nio.file.Paths;
import java.util.*;
import java.util.stream.Collectors;

/**
 * REST endpoint for evaluating DMN decision tables.
 *
 * Loads DMN files from the shared volume (DMN_SHARED_PATH env var, default /dmn).
 * Falls back to classpath if the shared folder is empty or missing.
 *
 * POST /{modelName}  — evaluates the named DMN model
 * POST /reload       — reloads all DMN files from the shared volume (called by .NET after a save)
 */
@Path("/")
@ApplicationScoped
@Produces(MediaType.APPLICATION_JSON)
@Consumes(MediaType.APPLICATION_JSON)
public class DecisionResource {

    private volatile DMNRuntime dmnRuntime;
    private final Object reloadLock = new Object();

    void onStart(@Observes StartupEvent ev) {
        dmnRuntime = buildRuntime();
    }

    /**
     * POST /dmn/reload — reloads all DMN files from the shared volume.
     * Called by ElsaServer after a rule save in Studio.
     * Path "dmn/reload" is a literal two-segment path and does NOT conflict
     * with the single-segment {modelName} template below.
     */
    @POST
    @Path("dmn/reload")
    @Consumes(MediaType.WILDCARD)
    public Response reload() {
        try {
            synchronized (reloadLock) {
                dmnRuntime = buildRuntime();
            }
            List<String> loaded = dmnRuntime.getModels().stream()
                .map(DMNModel::getName)
                .collect(Collectors.toList());
            System.out.println("[DecisionResource] Reloaded via /dmn/reload: " + loaded);
            return Response.ok(Map.of("reloaded", loaded)).build();
        } catch (Exception e) {
            System.err.println("[DecisionResource] Reload failed: " + e.getMessage());
            return Response.status(500).entity(Map.of("error", e.getMessage())).build();
        }
    }

    @POST
    @Path("{modelName}")
    public Response evaluate(
            @PathParam("modelName") String modelName,
            Map<String, Object> inputs) {

        DMNRuntime runtime = dmnRuntime;
        DMNModel model = runtime.getModels().stream()
                .filter(m -> m.getName().equalsIgnoreCase(modelName))
                .findFirst()
                .orElse(null);

        if (model == null) {
            List<String> available = runtime.getModels().stream()
                    .map(DMNModel::getName)
                    .collect(Collectors.toList());
            return Response.status(404)
                    .entity(Map.of("error", "No decision model found: " + modelName, "available", available))
                    .build();
        }

        DMNContext ctx = runtime.newContext();
        if (inputs != null) inputs.forEach(ctx::set);

        DMNResult result = runtime.evaluateAll(model, ctx);
        if (result.hasErrors()) {
            List<String> msgs = result.getMessages().stream().map(Object::toString).collect(Collectors.toList());
            return Response.status(500).entity(Map.of("errors", msgs)).build();
        }

        return Response.ok(result.getContext().getAll()).build();
    }

    private DMNRuntime buildRuntime() {
        KieServices ks = KieServices.Factory.get();
        KieFileSystem kfs = ks.newKieFileSystem();
        KieModuleModel kmm = ks.newKieModuleModel();
        kfs.writeKModuleXML(kmm.toXML());

        String sharedPath = System.getenv("DMN_SHARED_PATH");
        if (sharedPath == null || sharedPath.isBlank()) sharedPath = "/dmn";

        java.nio.file.Path dmnDir = Paths.get(sharedPath);
        int loaded = 0;

        // Load from shared volume (preferred — no rebuild needed when rules change).
        if (Files.isDirectory(dmnDir)) {
            try {
                List<java.nio.file.Path> dmnFiles = Files.list(dmnDir)
                    .filter(p -> p.toString().endsWith(".dmn"))
                    .collect(Collectors.toList());

                for (java.nio.file.Path file : dmnFiles) {
                    byte[] bytes = Files.readAllBytes(file);
                    String name = file.getFileName().toString();
                    kfs.write("src/main/resources/" + name,
                        ks.getResources().newByteArrayResource(bytes).setResourceType(ResourceType.DMN));
                    System.out.println("[DecisionResource] Loaded from volume: " + name);
                    loaded++;
                }
            } catch (Exception e) {
                System.err.println("[DecisionResource] Error reading shared volume: " + e.getMessage());
            }
        }

        // Fall back to classpath if volume is empty or unavailable.
        if (loaded == 0) {
            System.out.println("[DecisionResource] Shared volume empty/unavailable — falling back to classpath.");
            String[] classpath = {"greeting", "DiscountTable"};
            for (String name : classpath) {
                try (InputStream is = getClass().getClassLoader().getResourceAsStream(name + ".dmn")) {
                    if (is != null) {
                        byte[] bytes = is.readAllBytes();
                        kfs.write("src/main/resources/" + name + ".dmn",
                            ks.getResources().newByteArrayResource(bytes).setResourceType(ResourceType.DMN));
                        System.out.println("[DecisionResource] Loaded from classpath: " + name + ".dmn");
                    }
                } catch (Exception e) {
                    System.err.println("[DecisionResource] Failed to load classpath DMN: " + name + " — " + e.getMessage());
                }
            }
        }

        KieBuilder kb = ks.newKieBuilder(kfs).buildAll();
        List<Message> errors = kb.getResults().getMessages(Message.Level.ERROR);
        if (!errors.isEmpty()) {
            throw new RuntimeException("[DecisionResource] DMN build failed: " + errors);
        }

        KieContainer kc = ks.newKieContainer(ks.getRepository().getDefaultReleaseId());
        DMNRuntime runtime = kc.newKieSession().getKieRuntime(DMNRuntime.class);

        System.out.println("[DecisionResource] Ready. Models: " +
            runtime.getModels().stream().map(DMNModel::getName).collect(Collectors.joining(", ")));

        return runtime;
    }
}
