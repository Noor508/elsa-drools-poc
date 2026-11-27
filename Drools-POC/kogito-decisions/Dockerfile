# Dockerfile — Kogito Decisions (multi-stage build)
#
# Stage 1 (build): Maven + JDK 17 to compile the Quarkus project.
#   - Kogito scans src/main/resources/ for .dmn files at build time.
#   - Code for the REST endpoints is generated automatically — no Java to write.
#
# Stage 2 (runtime): Slim JRE 17 image to run the compiled Quarkus app.
#
# IMPORTANT: Rebuild this image whenever a .dmn file changes:
#   docker-compose up -d --build

# ─── Stage 1: build ──────────────────────────────────────────────────────────
FROM maven:3.9-eclipse-temurin-25 AS build

WORKDIR /app

# Corporate network fix: the SSL inspection proxy presents a certificate that
# Java's default truststore does not recognise.  Tell Maven/Aether to skip TLS
# verification for all outbound artifact downloads (build stage only — the
# runtime image in Stage 2 makes no outbound connections).
ENV MAVEN_OPTS="-Dmaven.wagon.http.ssl.insecure=true \
                -Dmaven.wagon.http.ssl.allowall=true \
                -Daether.connector.https.securityMode=insecure"

# Copy Maven descriptor first (layer-cached when pom.xml does not change)
COPY pom.xml .
# Download all dependencies before copying source (improves cache efficiency)
RUN mvn dependency:go-offline -q

# Copy DMN files and source code
COPY src ./src

# Package the Quarkus app (skips tests to keep the image build fast)
RUN mvn package -DskipTests -q

# ─── Stage 2: runtime ────────────────────────────────────────────────────────
FROM eclipse-temurin:25-jdk

WORKDIR /app

# Copy the Quarkus fast-jar from the build stage
COPY --from=build /app/target/quarkus-app /app

# Expose the HTTP port
EXPOSE 8080

# Start the Quarkus application
CMD ["java", "-jar", "/app/quarkus-run.jar"]
