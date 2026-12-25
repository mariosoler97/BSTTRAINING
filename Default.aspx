<%@ Page Title="Inicio" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Default.aspx.vb" Inherits="TESTOPENCLAUDE._Default" %>
<%@ Register TagPrefix="bst" TagName="AddWorkoutDialog" Src="~/Controls/AddWorkoutDialog.ascx" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Panel ID="pnlClubToday" runat="server" Visible="false" CssClass="club-today">
        <asp:Repeater ID="rptClubToday" runat="server" OnItemCommand="rptClubToday_ItemCommand">
            <ItemTemplate>
                <article class="club-today-card">
                    <div class="club-today-copy">
                        <span class="eyebrow">Entrenamiento del club · hoy</span>
                        <h2><%#: Eval("Workout.Title") %></h2>
                        <asp:PlaceHolder runat="server" Visible='<%# Not String.IsNullOrWhiteSpace(CStr(Eval("Workout.Description"))) %>'>
                            <p><%#: Eval("Workout.Description") %></p>
                        </asp:PlaceHolder>
                        <span class="club-today-meta"><%#: Eval("Workout.SummaryText") %> · ~<%# Eval("Minutes") %> min</span>
                    </div>
                    <div class="club-today-actions">
                        <asp:PlaceHolder runat="server" Visible='<%# CInt(Eval("DayId")) = 0 %>'>
                            <asp:Button runat="server" CssClass="btn btn-accent btn-lg" Text="Hacerlo hoy" CommandName="Take" CommandArgument='<%# Eval("Workout.ClubWorkoutId") %>' CausesValidation="false" />
                        </asp:PlaceHolder>
                        <asp:PlaceHolder runat="server" Visible='<%# CInt(Eval("DayId")) > 0 %>'>
                            <a class="btn btn-accent btn-lg" href="<%# "Day.aspx?id=" & CStr(Eval("DayId")) %>"><%#: If(CBool(Eval("Done")), "Ver de nuevo", "Ir al entrenamiento") %></a>
                        </asp:PlaceHolder>
                        <span class="small muted"><%#: If(CBool(Eval("Done")), "¡Hecho! Ya cuenta en tu historial.", If(CInt(Eval("DayId")) > 0, "Ya está en tu semana.", "Se añade a tu semana.")) %></span>
                    </div>
                </article>
            </ItemTemplate>
        </asp:Repeater>
    </asp:Panel>

    <section class="hero">
        <%-- 0.130: lo primero es el entrenamiento que toca; la presentación solo sale si todavía no hay ningún plan. --%>
        <asp:Panel ID="pnlFocus" runat="server" Visible="false" CssClass="home-focus">
            <span class="eyebrow"><asp:Literal ID="litFocusKicker" runat="server" /></span>
            <h1><asp:Literal ID="litFocusTitle" runat="server" /></h1>
            <p class="home-focus-sub"><asp:Literal ID="litFocusText" runat="server" /></p>
            <asp:Panel ID="pnlFocusMeta" runat="server" CssClass="day-meta">
                <span class="meta-pill"><strong><asp:Literal ID="litFocusMinutes" runat="server" /></strong> min</span>
                <span class="meta-pill"><strong><asp:Literal ID="litFocusBlocks" runat="server" /></strong> bloques</span>
                <span class="meta-pill"><asp:Literal ID="litFocusEquipment" runat="server" /></span>
            </asp:Panel>
            <div class="hero-actions">
                <asp:HyperLink ID="lnkFocus" runat="server" CssClass="btn btn-accent btn-lg" />
                <asp:HyperLink ID="lnkNextPlan" runat="server" CssClass="btn btn-ghost" />
            </div>
            <asp:HyperLink ID="lnkFocusOther" runat="server" Visible="false" CssClass="home-focus-other" />
        </asp:Panel>

        <asp:Panel ID="pnlIntro" runat="server" CssClass="hero-copy">
            <div class="hero-logo">
                <img class="logo-on-light" src="<%: ResolveUrl("~/Content/Images/logo-bst-training-dark.png") %>" alt="BST Training · Bakio Surf Taldea" width="686" height="360" />
                <img class="logo-on-dark" src="<%: ResolveUrl("~/Content/Images/logo-bst-training.png") %>" alt="BST Training · Bakio Surf Taldea" width="686" height="360" />
            </div>
            <span class="eyebrow">Entrenamiento funcional</span>
            <h1>Tu fuerza se construye <span class="accent">una semana</span> a la vez.</h1>
            <p class="hero-lead">
                Planes de cinco días con calentamiento, fuerza, core y boxeo opcional. Elige tu material,
                revisa los ejercicios y deja que BST Training prepare la próxima semana.
            </p>
            <div class="hero-actions">
                <a class="btn btn-accent btn-lg" href="<%: ResolveUrl("~/CreatePlan.aspx") %>">Crear la próxima semana</a>
            </div>
        </asp:Panel>

        <aside class="hero-panel">
            <asp:Panel ID="pnlNoPlan" runat="server" Visible="false">
                <div>
                    <span class="plan-kicker">Próxima semana</span>
                    <h2 class="hero-plan-title">Todavía no hay plan</h2>
                    <p class="hero-plan-sub">Crea tu primera semana en menos de un minuto. Nosotros nos encargamos de la estructura.</p>
                </div>
                <div class="hero-plan-actions">
                    <a class="btn btn-accent btn-sm" href="<%: ResolveUrl("~/CreatePlan.aspx") %>">Empezar ahora</a>
                    <button type="button" class="btn btn-ghost btn-sm" data-cal-add-pick aria-haspopup="dialog">Añadir solo un día</button>
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlPlan" runat="server" Visible="false" CssClass="hero-plan-card" data-card-link="">
                <div>
                    <span class="plan-kicker"><asp:Literal ID="litPlanKicker" runat="server" /></span>
                    <h2 class="hero-plan-title"><asp:HyperLink ID="lnkPlan" runat="server" CssClass="hero-plan-link" data-card-link-target=""><asp:Literal ID="litPlanTitle" runat="server" /></asp:HyperLink></h2>
                    <p class="hero-plan-sub"><asp:Literal ID="litPlanEquipment" runat="server" /></p>
                </div>

                <div>
                    <div class="hero-progress-label">
                        <span><asp:Literal ID="litPlanProgressLabel" runat="server" /></span>
                        <strong><asp:Literal ID="litPlanProgressPercent" runat="server" /></strong>
                    </div>
                    <div class="progress" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="<%= PlanProgressPercent %>">
                        <div class="progress-bar" style="width: <%= PlanProgressPercent %>%"></div>
                    </div>
                </div>

                <asp:Repeater ID="rptWeekStrip" runat="server">
                    <HeaderTemplate><div class="week-strip"></HeaderTemplate>
                    <ItemTemplate>
                        <a class="<%#: Eval("StripCss") %>" href="<%# Eval("DayUrl") %>" title="<%#: Eval("Title") %>">
                            <span><%#: Eval("DayShort") %></span>
                            <span class="strip-date"><%# Eval("DateNumber") %></span>
                            <span><%#: Eval("StatusLabel") %></span>
                        </a>
                    </ItemTemplate>
                    <FooterTemplate></div></FooterTemplate>
                </asp:Repeater>

                <div class="hero-plan-actions">
                    <asp:HyperLink ID="lnkContinue" runat="server" CssClass="btn btn-ghost btn-sm" Text="Ver la semana" />
                    <button type="button" class="btn btn-ghost btn-sm" data-cal-add-pick aria-haspopup="dialog"><span class="btn-plus" aria-hidden="true">+</span> Añadir entrenamiento</button>
                </div>
            </asp:Panel>
        </aside>
    </section>

    <%-- 0.165: primeros pasos, hasta completarlos (TrainingService.GetFirstSteps). --%>
    <asp:Panel ID="pnlSteps" runat="server" Visible="false" CssClass="panel first-steps">
        <div class="panel-head">
            <div>
                <h2>Primeros pasos</h2>
                <p><asp:Literal ID="litStepsText" runat="server" /></p>
            </div>
        </div>
        <ol class="first-steps-list">
            <asp:Repeater ID="rptSteps" runat="server">
                <ItemTemplate>
                    <li class="first-step <%# Eval("State") %>">
                        <span class="first-step-mark" aria-hidden="true"><%# If(CStr(Eval("State")) = "is-done", "✓", CStr(Container.ItemIndex + 1)) %></span>
                        <span class="first-step-copy">
                            <strong><%#: Eval("Title") %><asp:PlaceHolder runat="server" Visible='<%# CStr(Eval("State")) = "is-done" %>'><span class="visually-hidden">: hecho</span></asp:PlaceHolder></strong>
                            <asp:PlaceHolder runat="server" Visible='<%# CStr(Eval("State")) <> "is-done" %>'><span><%#: Eval("Text") %></span></asp:PlaceHolder>
                        </span>
                        <asp:PlaceHolder runat="server" Visible='<%# CStr(Eval("State")) = "is-next" %>'>
                            <a class="btn btn-accent btn-sm" href="<%#: ResolveUrl(CStr(Eval("Url"))) %>"><%#: Eval("Action") %></a>
                        </asp:PlaceHolder>
                    </li>
                </ItemTemplate>
            </asp:Repeater>
        </ol>
    </asp:Panel>

    <section class="stats-grid" aria-label="Resumen de actividad">
        <article class="stat-card">
            <span class="stat-icon">
                <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="4.5" y="4.5" width="15" height="15" rx="3"></rect><path d="m8.5 12 2.2 2.2 4.8-4.8"></path></svg>
            </span>
            <span class="stat-value"><asp:Literal ID="litStatSessions" runat="server" /></span>
            <span class="stat-label">Sesiones completadas</span>
        </article>
        <article class="stat-card">
            <span class="stat-icon">
                <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="8.5"></circle><path d="M12 7.5V12l3 2"></path></svg>
            </span>
            <span class="stat-value"><asp:Literal ID="litStatMinutes" runat="server" /></span>
            <span class="stat-label">Minutos acumulados</span>
        </article>
        <article class="stat-card">
            <span class="stat-icon">
                <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="3.5" y="5" width="17" height="15" rx="2.5"></rect><path d="M3.5 9h17M8 3v4M16 3v4"></path><path d="M8 13h2M14 13h2M8 16.5h2M14 16.5h2"></path></svg>
            </span>
            <span class="stat-value"><asp:Literal ID="litStatMonth" runat="server" /></span>
            <span class="stat-label">Sesiones este mes</span>
        </article>
        <article class="stat-card">
            <span class="stat-icon">
                <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M3 17l6-6 4 4 7-8"></path><path d="M14 7h6v6"></path></svg>
            </span>
            <span class="stat-value"><asp:Literal ID="litStatStreak" runat="server" /></span>
            <span class="stat-label">Días de racha</span>
        </article>
    </section>

    <div class="dashboard-grid">
        <section class="panel">
            <div class="panel-head">
                <div>
                    <h2>Últimos entrenamientos</h2>
                    <p>Tu historial reciente, siempre a mano.</p>
                </div>
                <a class="link-btn" href="<%: ResolveUrl("~/Calendar.aspx#historial") %>">Ver historial</a>
            </div>

            <asp:Repeater ID="rptRecent" runat="server">
                <HeaderTemplate><div class="activity-list"></HeaderTemplate>
                <ItemTemplate>
                    <a class="activity-row" href="<%# Eval("DayUrl") %>">
                        <span class="activity-date">
                            <span class="num"><%# Eval("DateNumber") %></span>
                            <%#: Eval("MonthShort") %>
                        </span>
                        <span class="activity-main">
                            <h3><%#: Eval("Title") %></h3>
                            <p><%#: Eval("Focus") %> · <%#: Eval("DurationText") %> · <%#: Eval("SetsText") %></p>
                        </span>
                        <span class="activity-meta"><%#: Eval("CompletedTimeText") %></span>
                    </a>
                </ItemTemplate>
                <FooterTemplate></div></FooterTemplate>
            </asp:Repeater>

            <asp:Panel ID="pnlNoRecent" runat="server" Visible="false">
                <div class="empty-state">
                    <div class="empty-icon">
                        <svg viewBox="0 0 24 24" width="30" height="30" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="8.5"></circle><path d="M12 7.5V12l3 2"></path></svg>
                    </div>
                    <h2>Aún no hay sesiones</h2>
                    <p>Cuando completes tu primer entrenamiento aparecerá aquí y en el calendario.</p>
                </div>
            </asp:Panel>
        </section>

        <%-- Solo hasta la primera sesión (0.167). --%>
        <% If pnlNoRecent.Visible Then %>
        <aside class="panel">
            <div class="panel-head">
                <div>
                    <h2>Cómo funciona</h2>
                    <p>Tres pasos y listo.</p>
                </div>
            </div>
            <div class="summary-list">
                <div class="summary-row">
                    <span><strong>01</strong> · Elige tu material</span>
                </div>
                <div class="summary-row">
                    <span><strong>02</strong> · Revisa los ejercicios</span>
                </div>
                <div class="summary-row">
                    <span><strong>03</strong> · Entrena con temporizador</span>
                </div>
            </div>
            <p class="fine-print">
                Cada día incluye calentamiento y bloques de fuerza, metabólico, core o boxeo.
                Puedes repetir una sesión tantas veces como quieras.
            </p>
            <a class="btn btn-outline-accent btn-block" href="<%: ResolveUrl("~/CreatePlan.aspx") %>">Preparar nueva semana</a>
        </aside>
        <% End If %>
    </div>

    <bst:AddWorkoutDialog ID="ucAddWorkout" runat="server" />

</asp:Content>
