<%@ Page Title="Crear semana" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="CreatePlan.aspx.vb" Inherits="TESTOPENCLAUDE.CreatePlan" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Panel ID="pnlStep1" runat="server">
        <div class="page-head create-head">
            <div>
                <span class="eyebrow">Nueva semana</span>
                <h1>Diseña tu semana</h1>
                <p>Dinos qué material tienes, cuántos días quieres boxear y cuánto debe durar cada sesión. Después podrás revisar todos los ejercicios antes de crear el plan.</p>
            </div>
            <div class="head-actions">
                <a class="btn btn-ghost" href="<%: ResolveUrl("~/Default.aspx") %>">Volver al inicio</a>
            </div>
        </div>

        <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="form-message is-visible">
            <asp:Literal ID="litMessage" runat="server" />
        </asp:Panel>

        <div class="create-grid">
            <section class="panel">
                <div class="panel-head">
                    <div>
                        <h2>1. ¿Qué material tienes?</h2>
                        <p>Marca todo lo que puedas usar. Siempre incluimos ejercicios de peso corporal.</p>
                    </div>
                </div>

                <asp:Repeater ID="rptEquipment" runat="server">
                    <HeaderTemplate><div class="equipment-grid"></HeaderTemplate>
                    <ItemTemplate>
                        <label class="equipment-card">
                            <asp:CheckBox ID="chkEquipment" runat="server" />
                            <asp:HiddenField ID="hfMask" runat="server" Value='<%# Eval("Mask") %>' />
                            <span class="equip-icon"><%# Eval("IconSvg") %></span>
                            <span class="equip-copy">
                                <span class="equip-title"><%#: Eval("Name") %></span>
                            </span>
                        </label>
                    </ItemTemplate>
                    <FooterTemplate></div></FooterTemplate>
                </asp:Repeater>

                <div class="field weekday-field">
                    <span class="field-label" id="weekdaysLabel">¿Qué días quieres entrenar?</span>
                    <asp:CheckBoxList ID="cblWeekdays" runat="server" RepeatLayout="Flow" RepeatDirection="Horizontal" CssClass="chip-checks weekday-checks" aria-labelledby="weekdaysLabel">
                        <asp:ListItem Value="0" Text="Lunes" />
                        <asp:ListItem Value="1" Text="Martes" />
                        <asp:ListItem Value="2" Text="Miércoles" />
                        <asp:ListItem Value="3" Text="Jueves" />
                        <asp:ListItem Value="4" Text="Viernes" />
                        <asp:ListItem Value="5" Text="Sábado" />
                        <asp:ListItem Value="6" Text="Domingo" />
                    </asp:CheckBoxList>
                    <span class="field-hint" id="weekdaysHint">Los demás días serán de descanso. Puedes mover o suspender cualquier entrenamiento más tarde desde la semana o el calendario.</span>
                </div>

                <div class="create-options">
                    <div class="field">
                        <label for="<%= ddlBoxingDays.ClientID %>">Días de boxeo</label>
                        <asp:DropDownList ID="ddlBoxingDays" runat="server" CssClass="form-select">
                            <asp:ListItem Value="0" Text="Sin boxeo" />
                            <asp:ListItem Value="1" Text="1 día" />
                            <asp:ListItem Value="2" Text="2 días" Selected="True" />
                            <asp:ListItem Value="3" Text="3 días" />
                        </asp:DropDownList>
                    </div>
                    <div class="field">
                        <label for="<%= ddlDuration.ClientID %>">Duración de cada sesión</label>
                        <asp:DropDownList ID="ddlDuration" runat="server" CssClass="form-select" />
                        <span class="field-hint">Hasta 75 min: más minutos son más ejercicios, no ejercicios más largos.</span>
                    </div>
                </div>
            </section>

            <aside class="panel">
                <div class="panel-head">
                    <div>
                        <h2>2. Elige la semana</h2>
                        <p>Por defecto preparamos la próxima semana.</p>
                    </div>
                </div>

                <div class="field">
                    <label for="<%= txtWeekStart.ClientID %>">Inicio de semana</label>
                    <asp:TextBox ID="txtWeekStart" runat="server" TextMode="Date" CssClass="form-control" />
                </div>
                <p class="fine-print" style="margin-top:-8px;margin-bottom:18px;">
                    Se ajustará automáticamente al lunes. <asp:Literal ID="litWeekRange" runat="server" />
                </p>

                <div class="summary-list">
                    <div class="summary-row"><span>Días de entrenamiento</span><strong id="summaryTrainingDays"><asp:Literal ID="litSummaryTrainingDays" runat="server" /></strong></div>
                    <div class="summary-row"><span>Días de boxeo</span><strong id="summaryBoxingDays"><asp:Literal ID="litSummaryBoxing" runat="server" /></strong></div>
                    <div class="summary-row"><span>Duración por sesión</span><strong id="summaryDuration"><asp:Literal ID="litSummaryDuration" runat="server" /></strong></div>
                    <div class="summary-row"><span>Peso corporal</span><strong>Siempre incluido</strong></div>
                </div>

                <asp:Button ID="btnPreview" runat="server" CssClass="btn btn-accent btn-block btn-lg create-preview" Text="Ver ejercicios disponibles" OnClick="btnPreview_Click" />
                <p class="fine-print">No se guarda nada todavía. Primero verás la lista completa de ejercicios y podrás quitar los que no quieras.</p>
            </aside>
        </div>

        <%-- 0.144: en el móvil, el mismo botón siempre visible abajo (el de arriba se oculta). --%>
        <div class="sticky-cta">
            <asp:Button ID="btnPreviewSticky" runat="server" CssClass="btn btn-accent btn-lg" Text="Ver ejercicios disponibles" OnClick="btnPreview_Click" />
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlStep2" runat="server" Visible="false">
        <div class="page-head">
            <div>
                <span class="eyebrow">Paso final</span>
                <h1>Revisa tu plan</h1>
                <p>Estos son todos los ejercicios disponibles con el material seleccionado. Desmarca los que no quieras incluir.</p>
            </div>
            <div class="head-actions">
                <asp:Button ID="btnBackTop" runat="server" CssClass="btn btn-ghost" Text="Cambiar material" OnClick="btnBack_Click" CausesValidation="false" />
            </div>
        </div>

        <asp:Panel ID="pnlExisting" runat="server" Visible="false" CssClass="alert-box">
            <asp:Literal ID="litExisting" runat="server" />
        </asp:Panel>

        <div class="review-layout">
            <section class="panel">
                <div class="panel-head">
                    <div>
                        <h2>Ejercicios disponibles</h2>
                        <p>La lista se adapta al material y al boxeo. Desmarca lo que prefieras evitar.</p>
                    </div>
                    <div class="bulk-actions">
                        <button type="button" class="link-btn" onclick="forjaCheckAll(true)">Marcar todo</button>
                        <button type="button" class="link-btn" onclick="forjaCheckAll(false)">Desmarcar todo</button>
                    </div>
                </div>

                <div class="exercise-groups">
                    <asp:Panel ID="pnlWarmupGroup" runat="server" CssClass="exercise-group" Visible="false">
                        <h3>Calentamiento <span><asp:Literal ID="litWarmupCount" runat="server" /> ejercicios</span></h3>
                        <asp:CheckBoxList ID="cblWarmup" runat="server" RepeatLayout="UnorderedList" RepeatDirection="Vertical" CssClass="check-list" />
                    </asp:Panel>

                    <asp:Panel ID="pnlStrengthGroup" runat="server" CssClass="exercise-group" Visible="false">
                        <h3>Fuerza <span><asp:Literal ID="litStrengthCount" runat="server" /> ejercicios</span></h3>
                        <asp:CheckBoxList ID="cblStrength" runat="server" RepeatLayout="UnorderedList" RepeatDirection="Vertical" CssClass="check-list" />
                    </asp:Panel>

                    <asp:Panel ID="pnlConditioningGroup" runat="server" CssClass="exercise-group" Visible="false">
                        <h3>Metabólico y cardio <span><asp:Literal ID="litConditioningCount" runat="server" /> ejercicios</span></h3>
                        <asp:CheckBoxList ID="cblConditioning" runat="server" RepeatLayout="UnorderedList" RepeatDirection="Vertical" CssClass="check-list" />
                    </asp:Panel>

                    <asp:Panel ID="pnlCoreGroup" runat="server" CssClass="exercise-group" Visible="false">
                        <h3>Core <span><asp:Literal ID="litCoreCount" runat="server" /> ejercicios</span></h3>
                        <asp:CheckBoxList ID="cblCore" runat="server" RepeatLayout="UnorderedList" RepeatDirection="Vertical" CssClass="check-list" />
                    </asp:Panel>

                    <asp:Panel ID="pnlBoxingGroup" runat="server" CssClass="exercise-group" Visible="false">
                        <h3>Boxeo <span><asp:Literal ID="litBoxingCount" runat="server" /> ejercicios</span></h3>
                        <asp:CheckBoxList ID="cblBoxing" runat="server" RepeatLayout="UnorderedList" RepeatDirection="Vertical" CssClass="check-list" />
                    </asp:Panel>
                </div>
            </section>

            <aside class="review-side">
                <section class="panel">
                    <div class="panel-head">
                        <div>
                            <h2>Resumen</h2>
                            <p>Todo listo para crear.</p>
                        </div>
                    </div>

                    <div class="summary-list">
                        <div class="summary-row"><span>Semana</span><strong><asp:Literal ID="litReviewWeek" runat="server" /></strong></div>
                        <div class="summary-row"><span>Material</span><strong><asp:Literal ID="litReviewEquipment" runat="server" /></strong></div>
                        <div class="summary-row"><span>Días de entrenamiento</span><strong><asp:Literal ID="litReviewTrainingDays" runat="server" /></strong></div>
                        <div class="summary-row"><span>Boxeo</span><strong><asp:Literal ID="litReviewBoxing" runat="server" /></strong></div>
                        <div class="summary-row review-duration" id="reviewDuration" data-mask="<%= ReviewMask %>" data-weekdays="<%= ReviewWeekdays %>" data-boxing="<%= ReviewBoxing %>" data-max="<%= ReviewMax %>">
                            <label for="<%= ddlReviewDuration.ClientID %>">Duración por sesión</label>
                            <asp:DropDownList ID="ddlReviewDuration" runat="server" CssClass="form-select form-select-sm" />
                        </div>
                        <p class="fine-print review-duration-hint" id="reviewDurationHint"><asp:Literal ID="litReviewDurationHint" runat="server" /></p>
                        <div class="summary-row"><span>Estructura</span><strong>3–4 bloques por sesión</strong></div>
                    </div>

                    <asp:Panel ID="pnlEvents" runat="server" Visible="false" CssClass="form-message is-visible is-warning club-event-warning">
                        <strong>Eventos del club esa semana</strong>
                        <ul class="club-event-list">
                            <asp:Literal ID="litEvents" runat="server" />
                        </ul>
                    </asp:Panel>

                    <asp:Panel ID="pnlAdapt" runat="server" Visible="false" CssClass="adapt-box">
                        <span class="eyebrow">Según tu semana anterior</span>
                        <strong class="adapt-headline"><asp:Literal ID="litAdaptHeadline" runat="server" /></strong>
                        <p class="adapt-history"><asp:Literal ID="litAdaptHistory" runat="server" /></p>
                        <p class="adapt-reason"><asp:Literal ID="litAdaptReason" runat="server" /></p>
                        <label class="adapt-toggle">
                            <asp:CheckBox ID="chkAdapt" runat="server" Checked="true" />
                            <span>Ajustar la intensidad automáticamente</span>
                        </label>
                    </asp:Panel>

                    <asp:Panel ID="pnlStep2Message" runat="server" Visible="false" CssClass="form-message is-visible">
                        <asp:Literal ID="litStep2Message" runat="server" />
                    </asp:Panel>

                    <asp:Button ID="btnCreate" runat="server" CssClass="btn btn-accent btn-block btn-lg" Text="Crear entrenamientos" OnClick="btnCreate_Click" CausesValidation="false" />
                    <asp:Button ID="btnBack" runat="server" CssClass="btn btn-ghost btn-block" Text="Volver atrás" OnClick="btnBack_Click" CausesValidation="false" />
                    <p class="fine-print">
                        Si ya existe un plan para esa semana y todavía no tiene sesiones, se sustituirá.
                        Si ya tiene sesiones completadas, se conservará para no perder tu historial.
                    </p>
                </section>
            </aside>
        </div>
    </asp:Panel>

    <script>
        (function () {
            var weekdayBox = document.getElementById("<%= cblWeekdays.ClientID %>");
            var weekdayChecks = weekdayBox ? weekdayBox.querySelectorAll("input[type=checkbox]") : [];
            var weekdayHint = document.getElementById("weekdaysHint");
            var weekdayHintText = weekdayHint ? weekdayHint.textContent : "";
            var boxing = document.getElementById("<%= ddlBoxingDays.ClientID %>");
            var duration = document.getElementById("<%= ddlDuration.ClientID %>");
            var daysText = document.getElementById("summaryTrainingDays");
            var boxingText = document.getElementById("summaryBoxingDays");
            var durationText = document.getElementById("summaryDuration");

            function selectedText(select) {
                return select && select.selectedIndex >= 0 ? select.options[select.selectedIndex].text : "";
            }

            function checkedDays() {
                return Array.prototype.filter.call(weekdayChecks, function (c) { return c.checked; });
            }

            function daysSummary() {
                var list = checkedDays();
                if (!list.length) { return "Ninguno"; }
                var names = list.map(function (c) {
                    var label = weekdayBox.querySelector("label[for='" + c.id + "']");
                    return label ? label.textContent.slice(0, 3) : "";
                });
                return list.length + (list.length === 1 ? " día · " : " días · ") + names.join(", ");
            }

            function syncBoxingLimit() {
                if (!boxing) { return; }
                var max = Math.min(3, checkedDays().length);
                for (var i = 0; i < boxing.options.length; i += 1) {
                    boxing.options[i].disabled = parseInt(boxing.options[i].value, 10) > max;
                }
                if (parseInt(boxing.value, 10) > max) {
                    boxing.value = String(max);
                }
            }

            function updateSummary() {
                syncBoxingLimit();
                if (daysText) { daysText.textContent = daysSummary(); }
                if (weekdayHint) {
                    var none = checkedDays().length === 0;
                    weekdayHint.textContent = none ? "Marca al menos un día." : weekdayHintText;
                    weekdayHint.classList.toggle("is-warning", none);
                }
                if (boxingText) { boxingText.textContent = selectedText(boxing); }
                if (durationText) { durationText.textContent = selectedText(duration); }
            }

            // Paso 2: al desmarcar ejercicios baja la duración máxima posible (CreatePlan.aspx/MaxMinutes).
            var review = document.getElementById("reviewDuration");
            var reviewSelect = document.getElementById("<%= ddlReviewDuration.ClientID %>");
            var reviewHint = document.getElementById("reviewDurationHint");
            var pending = null;
            var requestId = 0;

            function applyMax(max) {
                if (!reviewSelect) { return; }
                var current = parseInt(reviewSelect.value, 10);
                var lowered = false;
                for (var i = 0; i < reviewSelect.options.length; i += 1) {
                    reviewSelect.options[i].disabled = parseInt(reviewSelect.options[i].value, 10) > max;
                }
                if (current > max) { reviewSelect.value = String(max); lowered = true; }
                if (reviewHint) {
                    reviewHint.textContent = "Con los ejercicios marcados, cada sesión puede durar hasta " + max + " min." +
                        (lowered ? " Hemos bajado la duración a " + max + " min." : "");
                    reviewHint.classList.toggle("is-warning", lowered);
                }
            }

            function refreshMax() {
                if (!review || !reviewSelect) { return; }
                var ids = Array.prototype.filter.call(document.querySelectorAll(".check-list input[type=checkbox]"), function (c) { return c.checked; })
                    .map(function (c) { var label = c.parentNode.querySelector("label"); return parseInt(c.value || (label && label.getAttribute("data-id")), 10); })
                    .filter(function (v) { return !isNaN(v); });
                var id = ++requestId;
                fetch("CreatePlan.aspx/MaxMinutes", {
                    method: "POST",
                    credentials: "same-origin",
                    headers: { "Content-Type": "application/json; charset=utf-8" },
                    body: JSON.stringify({
                        equipmentMask: parseInt(review.getAttribute("data-mask"), 10) || 0,
                        weekdays: (review.getAttribute("data-weekdays") || "").split(",").filter(Boolean).map(Number),
                        boxingDays: parseInt(review.getAttribute("data-boxing"), 10) || 0,
                        exerciseIds: ids
                    })
                }).then(function (r) { return r.json(); }).then(function (json) {
                    var data = json && json.d;
                    if (id === requestId && data && data.ok) { applyMax(data.max); }
                }).catch(function () { /* sin conexión: se comprueba al crear */ });
            }

            function scheduleMax() {
                if (pending) { window.clearTimeout(pending); }
                pending = window.setTimeout(refreshMax, 250);
            }

            if (review && reviewSelect) {
                Array.prototype.forEach.call(document.querySelectorAll(".check-list input[type=checkbox]"), function (c) {
                    c.addEventListener("change", scheduleMax);
                });
                document.addEventListener("bst:checkall", scheduleMax);
                var initialMax = parseInt(review.getAttribute("data-max"), 10);
                if (initialMax) { applyMax(initialMax); }
            }

            Array.prototype.forEach.call(weekdayChecks, function (c) { c.addEventListener("change", updateSummary); });
            if (boxing) { boxing.addEventListener("change", updateSummary); }
            if (duration) { duration.addEventListener("change", updateSummary); }
            updateSummary();
        })();
    </script>

</asp:Content>
