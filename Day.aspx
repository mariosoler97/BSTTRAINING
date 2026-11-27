<%@ Page Title="Entrenamiento" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Day.aspx.vb" Inherits="TESTOPENCLAUDE.Day" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Panel ID="pnlNotFound" runat="server" Visible="false">
        <div class="empty-state">
            <div class="empty-icon">
                <svg viewBox="0 0 24 24" width="30" height="30" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="8.5"></circle><path d="M9.6 9.5a2.5 2.5 0 1 1 3.6 2.3c-.8.4-1.2 1-1.2 1.9"></path><circle cx="12" cy="17" r=".9" fill="currentColor" stroke="none"></circle></svg>
            </div>
            <h1>No encontramos ese día</h1>
            <p>El enlace puede haber cambiado o el plan ya no existe. Vuelve a tu semana para elegir un entrenamiento.</p>
            <a class="btn btn-accent" href="<%: ResolveUrl("~/Week.aspx") %>">Ir a mi semana</a>
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlDay" runat="server" Visible="false">
        <a class="back-link" id="lnkBack" runat="server" href="#">
            <svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m14.5 5-7 7 7 7"></path></svg>
            Volver a la semana
        </a>

        <header class="day-hero">
            <span class="eyebrow"><asp:Literal ID="litDayEyebrow" runat="server" /></span>
            <h1><asp:Literal ID="litDayTitle" runat="server" /></h1>
            <p class="focus"><asp:Literal ID="litDayFocus" runat="server" /></p>

            <div class="day-meta">
                <span class="meta-pill"><strong><asp:Literal ID="litDayDuration" runat="server" /></strong> min estimados</span>
                <span class="meta-pill"><strong><asp:Literal ID="litDayBlocks" runat="server" /></strong> bloques</span>
                <span class="meta-pill"><asp:Literal ID="litDayEquipment" runat="server" /></span>
                <asp:Panel ID="pnlBoxingPill" runat="server" Visible="false" CssClass="meta-pill">
                    <strong>Boxeo</strong> incluido
                </asp:Panel>
                <span class="meta-pill group-pill">
                    <svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="9" cy="8" r="3"></circle><path d="M3.5 19c0-3 2.5-5.2 5.5-5.2s5.5 2.2 5.5 5.2"></path><path d="M16 5.2a3 3 0 0 1 0 5.6M17.5 14.2c1.8.7 3 2.4 3 4.8"></path></svg>
                    <label for="participantsSelect">Entrenan</label>
                    <select id="participantsSelect" class="group-select" data-day-id="<%= DayId %>">
                        <asp:Literal ID="litParticipantOptions" runat="server" />
                    </select>
                </span>
            </div>

            <div class="day-actions">
                <asp:Panel ID="pnlStart" runat="server" Visible="false">
                    <button type="button" class="btn btn-accent btn-lg" id="startWorkout" data-day-id="<%= DayId %>">
                        <svg viewBox="0 0 24 24" width="17" height="17" fill="currentColor" aria-hidden="true"><path d="M8 5.2v13.6c0 .8.9 1.3 1.6.9l10.1-6.8a1.1 1.1 0 0 0 0-1.8L9.6 4.3A1.1 1.1 0 0 0 8 5.2z"></path></svg>
                        Comenzar entrenamiento
                    </button>
                </asp:Panel>
                <a class="btn btn-ghost" href="<%: ResolveUrl("~/Calendar.aspx") %>">Ver calendario</a>
            </div>

            <asp:Panel ID="pnlCompleted" runat="server" Visible="false" CssClass="completed-banner">
                <span class="check">
                    <svg viewBox="0 0 24 24" width="13" height="13" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m5 12.5 4.4 4.4L19 7.5"></path></svg>
                </span>
                <span><asp:Literal ID="litCompletedText" runat="server" /></span>
            </asp:Panel>
        </header>

        <asp:Panel ID="pnlRest" runat="server" Visible="false" CssClass="rest-day-panel">
            <span class="eyebrow">Recuperación</span>
            <h2>Hoy toca descansar</h2>
            <p><asp:Literal ID="litRestText" runat="server" /></p>
            <p class="fine-print">Puedes caminar, moverte suave o hacer estiramientos. El descanso forma parte del plan.</p>
        </asp:Panel>

        <asp:Panel ID="pnlBlocks" runat="server" Visible="false" CssClass="blocks">
            <asp:Repeater ID="rptBlocks" runat="server">
                <ItemTemplate>
                    <section class="block-card block-<%#: Eval("BlockTypeCss") %>">
                        <header class="block-head">
                            <div class="block-icon"><%# Eval("Icon") %></div>
                            <div>
                                <span class="eyebrow"><%#: Eval("BlockType") %></span>
                                <h2><%#: Eval("Title") %></h2>
                                <p><%#: Eval("MetaText") %></p>
                            </div>
                        </header>
                        <div class="exercise-list">
                            <asp:Repeater ID="rptExercises" runat="server" DataSource='<%# Eval("Exercises") %>'>
                                <ItemTemplate>
                                    <article class="exercise-row">
                                        <div class="ex-index"><%# Container.ItemIndex + 1 %></div>
                                        <div class="ex-main">
                                            <h3><%#: Eval("Name") %></h3>
                                            <p><%#: Eval("Instructions") %></p>
                                            <div class="ex-tags">
                                                <span class="tag"><%#: Eval("Prescription") %></span>
                                                <span class="tag ghost"><%#: Eval("RestText") %></span>
                                                <span class="tag ghost"><%#: Eval("EquipmentLabel") %></span>
                                            </div>
                                        </div>
                                    </article>
                                </ItemTemplate>
                            </asp:Repeater>
                        </div>
                    </section>
                </ItemTemplate>
            </asp:Repeater>
        </asp:Panel>
    </asp:Panel>

    <div id="workoutPlayer" class="workout-player" hidden aria-hidden="true">
        <div class="wp-shell">
            <header class="wp-header">
                <button type="button" class="wp-close" id="wpClose" aria-label="Cerrar entrenamiento">
                    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"></path></svg>
                </button>
                <div class="wp-progress-wrap">
                    <div class="wp-progress-meta">
                        <span id="wpBlockLabel">Entrenamiento</span>
                        <span id="wpProgressLabel">0%</span>
                    </div>
                    <div class="wp-progress"><div class="wp-progress-bar" id="wpProgressBar"></div></div>
                </div>
            </header>

            <main class="wp-main" id="wpMain">
                <div class="wp-phase" id="wpPhase">Trabajo</div>
                <h2 id="wpTitle">Prepárate</h2>
                <p class="wp-subtitle" id="wpSubtitle"></p>
                <div class="wp-timer" id="wpTimer">00:30</div>
                <span class="wp-timer-unit" id="wpTimerUnit">segundos</span>
                <div class="wp-round" id="wpRound"></div>
                <div class="wp-dots" id="wpDots"></div>
                <p class="wp-instructions" id="wpInstructions"></p>
                <p class="wp-next" id="wpNext"></p>
                <p class="wp-save-state" id="wpSaveState"></p>
            </main>

            <footer class="wp-controls">
                <button type="button" class="wp-btn" id="wpPause">Pausar</button>
                <button type="button" class="wp-btn" id="wpSkip">Saltar</button>
                <button type="button" class="wp-btn" id="wpSkipExercise">Saltar ejercicio</button>
                <button type="button" class="wp-btn" id="wpSkipBlock">Saltar bloque</button>
                <button type="button" class="wp-btn is-stop" id="wpStop">Parar</button>
                <button type="button" class="wp-btn is-primary" id="wpDone">Serie completada</button>
            </footer>
        </div>
    </div>

    <script>
        <asp:Literal ID="litWorkoutJson" runat="server" />
    </script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/workout-player.js") %>"></script>

</asp:Content>
