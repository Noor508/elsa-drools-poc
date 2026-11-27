window.DmnEditor = (function () {
    let _modeler = null;

    /*
     * FIX: The dmn-js decision-table view does NOT create a .djs-parent ancestor,
     * so all CSS colour variables defined in diagram-js.css on .djs-parent are
     * unresolved → context menu + cell editors appear transparent.
     * Injecting the same variables onto :root fixes this generically for every
     * DMN file and every future dialog open.
     */
    function injectCssVariables() {
        const id = 'dmn-css-var-fix';
        if (document.getElementById(id)) return;
        const s = document.createElement('style');
        s.id = id;
        s.textContent = `
            :root {
                --color-grey-225-10-15:  hsl(225,10%,15%);
                --color-grey-225-10-35:  hsl(225,10%,35%);
                --color-grey-225-10-55:  hsl(225,10%,55%);
                --color-grey-225-10-75:  hsl(225,10%,75%);
                --color-grey-225-10-80:  hsl(225,10%,80%);
                --color-grey-225-10-85:  hsl(225,10%,85%);
                --color-grey-225-10-90:  hsl(225,10%,90%);
                --color-grey-225-10-95:  hsl(225,10%,95%);
                --color-grey-225-10-97:  hsl(225,10%,97%);
                --color-blue-205-100-45:            hsl(205,100%,45%);
                --color-blue-205-100-45-opacity-30: hsla(205,100%,45%,0.30);
                --color-blue-205-100-50:            hsl(205,100%,50%);
                --color-blue-205-100-50-opacity-15: hsla(205,100%,50%,0.15);
                --color-blue-205-100-70:            hsl(205,100%,70%);
                --color-blue-205-100-95:            hsl(205,100%,95%);
                --color-white:              hsl(0,0%,100%);
                --color-black:              hsl(0,0%,0%);
                --color-black-opacity-10:   hsla(0,0%,0%,0.10);
                --color-black-opacity-20:   hsla(0,0%,0%,0.20);
                --color-black-opacity-30:   hsla(0,0%,0%,0.30);
            }
        `;
        document.head.appendChild(s);
    }

    function injectStyles() {
        const id = 'dmn-editor-custom-styles';
        if (document.getElementById(id)) return;
        const s = document.createElement('style');
        s.id = id;
        s.textContent = `

            /* ═══ 1. REMOVE BPMN.IO BRANDING & NAVIGATION ═══ */
            .bjs-powered-by          { display: none !important; }
            .view-drd                { display: none !important; }

            /* ═══ 2. HIDE DECISION-TABLE-PROPERTIES BAR
                     Use height:0 NOT display:none — display:none removes the
                     element from the layout flow and breaks dmn-js's internal
                     click/hover coordinate calculations for the table cells. ═══ */
            .decision-table-properties {
                height: 0 !important;
                overflow: hidden !important;
                padding: 0 !important;
                margin: 0 !important;
                border: none !important;
                min-height: 0 !important;
            }

            /* ═══ 3. HIDE "WHEN / AND / THEN" CLAUSE LABELS
                     Same height:0 trick — keeps element in DOM layout flow so
                     the table coordinates remain correct. ═══ */
            .clause {
                display: block !important;
                height: 0 !important;
                overflow: hidden !important;
                line-height: 0 !important;
                font-size: 0 !important;
                padding: 0 !important;
                margin: 0 !important;
            }

            /* ═══ 4. HIDE TYPE LABELS (string / number / boolean) ═══ */
            .input-variable, .output-variable {
                display: block !important;
                height: 0 !important;
                overflow: hidden !important;
                line-height: 0 !important;
                font-size: 0 !important;
                padding: 0 !important;
                margin: 0 !important;
            }

            /* ═══ 5. REMOVE CLUTTER ═══ */
            .annotation                     { display: none !important; }
            .add-input, .add-output         { display: none !important; }
            .decision-table-header-separator { display: none !important; }
            .dmn-icon-drag                  { display: none !important; }

            /* ═══ 6. TABLE FILLS AVAILABLE WIDTH
                     Original: tjs-container is width:min-content → leaves empty
                     space on the right. Override so the table stretches to fill
                     the editor panel. Horizontal scroll kicks in automatically
                     via tjs-table-container's overflow:auto when columns are many. ═══ */
            .dmn-decision-table-container .tjs-container {
                width: 100% !important;
            }
            .dmn-decision-table-container .tjs-table {
                width: 100% !important;
                min-width: 100% !important;
            }

            /* ═══ 7. COLUMN HEADER ALIGNMENT
                     Default header is text-align:center; body cells are left-aligned.
                     Align headers left to match so column names sit above their values. ═══ */
            .dmn-decision-table-container thead th.input-cell,
            .dmn-decision-table-container thead th.output-cell {
                text-align: left !important;
                vertical-align: bottom !important;
            }
            .dmn-decision-table-container thead .input-label,
            .dmn-decision-table-container thead .output-label,
            .dmn-decision-table-container thead .input-expression,
            .dmn-decision-table-container thead .output-name {
                text-align: left !important;
                margin: 8px 4px 6px !important;
                font-size: 13px !important;
                font-weight: 600 !important;
                color: #374151 !important;
                display: block !important;
                -webkit-line-clamp: unset !important;
            }

            /* ═══ 8. CLEAN TABLE HEADER STYLING ═══ */
            .dmn-decision-table-container .tjs-table thead th {
                background: #f5f7fa !important;
                border-bottom: 2px solid #d1d5db !important;
            }

            /* ═══ 9. BODY ROW STYLING ═══ */
            .dmn-decision-table-container .tjs-table tbody td {
                vertical-align: middle !important;
            }
            .dmn-decision-table-container tbody tr:nth-child(2n) {
                background-color: #f9fafb !important;
            }

            /* ═══ 10. ROW-NUMBER COLUMN — hint at right-click ═══ */
            .dmn-decision-table-container td.rule-index {
                color: #9ca3af !important;
            }
            .dmn-decision-table-container tbody td:first-child {
                cursor: context-menu !important;
            }
            .dmn-decision-table-container tbody td:first-child:hover {
                background: #e0e7ff !important;
                color: #4338ca !important;
            }

            /* ═══ 11. CONTEXT MENU — solid background (belt+suspenders on top of
                       the CSS-variable fix above, in case any browser or future
                       dmn-js version resolves variables differently) ═══ */
            .dmn-decision-table-container .context-menu {
                background: #ffffff !important;
                border: 1px solid #d1d5db !important;
                box-shadow: 0 4px 16px rgba(0,0,0,0.15) !important;
                border-radius: 4px !important;
                z-index: 9999 !important;
            }
            .dmn-decision-table-container .context-menu .context-menu-container {
                background: #ffffff !important;
            }
            .dmn-decision-table-container .context-menu .context-menu-group-entry {
                background: #ffffff !important;
                color: #374151 !important;
            }
            .dmn-decision-table-container .context-menu .context-menu-group-entry:hover {
                background: #f3f4f6 !important;
            }
            .dmn-decision-table-container .context-menu .context-menu-group-entry.disabled {
                color: #9ca3af !important;
            }

            /* ═══ 12. CELL EDITOR POPUP — same solid-background treatment ═══ */
            .dmn-decision-table-container .context-menu.simple-string-edit,
            .dmn-decision-table-container .context-menu.simple-date-edit,
            .dmn-decision-table-container .context-menu.input-expression-edit,
            .dmn-decision-table-container .context-menu.simple-number-edit,
            .dmn-decision-table-container .context-menu.simple-boolean-edit,
            .dmn-decision-table-container .context-menu.output-edit,
            .dmn-decision-table-container .context-menu.input-edit {
                background: #ffffff !important;
            }
            .dmn-decision-table-container .dms-label {
                color: #374151 !important;
                font-weight: 600 !important;
            }
            .dmn-decision-table-container .dms-input {
                background: #ffffff !important;
                border: 1px solid #d1d5db !important;
                color: #111827 !important;
                border-radius: 3px !important;
            }
            .dmn-decision-table-container select.dms-input {
                background: #ffffff !important;
            }

            /* ═══ 13. RESIZE HANDLE — subtle ═══ */
            .resize-column-handle { opacity: 0 !important; }
            th:hover .resize-column-handle { opacity: 0.4 !important; }
        `;
        document.head.appendChild(s);

        /* Give browser one frame to apply CSS, then trigger dmn-js layout recalc */
        requestAnimationFrame(() => window.dispatchEvent(new Event('resize')));
    }

    return {
        async init(containerId, xmlContent) {
            /* CSS variable injection runs once per page load, before any modeler
               is created, so popups are always opaque for every DMN file */
            injectCssVariables();

            const container = document.getElementById(containerId);
            if (!container) {
                console.error('[DmnEditor] Container not found:', containerId);
                return false;
            }

            if (_modeler) {
                try { _modeler.destroy(); } catch (_) {}
                _modeler = null;
            }

            try {
                _modeler = new DmnJS({ container, width: '100%', height: '100%' });
                const result = await _modeler.importXML(xmlContent);
                if (result.warnings?.length > 0) {
                    console.warn('[DmnEditor] Import warnings:', result.warnings);
                }
                injectStyles();
                return true;
            } catch (e) {
                console.error('[DmnEditor] Failed to open DMN:', e);
                return false;
            }
        },

        async getXml() {
            if (!_modeler) return null;
            try {
                const { xml } = await _modeler.saveXML({ format: true });
                return xml;
            } catch (e) {
                console.error('[DmnEditor] Failed to export XML:', e);
                return null;
            }
        },

        destroy() {
            if (_modeler) {
                try { _modeler.destroy(); } catch (_) {}
                _modeler = null;
            }
        }
    };
})();
