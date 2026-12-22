<%@ Page Title="Modo invitado" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Guest.aspx.vb" Inherits="TESTOPENCLAUDE.GuestPage" %>
<%@ Register TagPrefix="bst" TagName="WorkoutPlayer" Src="~/Controls/WorkoutPlayer.ascx" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="guest-note" role="note">
        <span class="guest-note-badge">Modo invitado</span>
        <span>Puedes entrenar sin cuenta, pero no se guarda nada.</span>
        <a href="<%: ResolveUrl("~/Register.aspx") %>">Crear cuenta</a>
    </div>

    <%-- Paso 1: duración, personas y grupo --%>
    <asp:Panel ID="pnlGroups" runat="server">
        <div class="page-head">
            <div>
                <span class="eyebrow">Entrenamientos de prueba</span>
                <h1>¿Cómo quieres entrenar hoy?</h1>
                <p>Elige cuánto tiempo tienes, si entrenas solo o acompañado y qué quieres trabajar.</p>
            </div>
            <div class="head-actions">
                <a class="btn btn-ghost" href="<%: ResolveUrl("~/Timer.aspx") %>">Solo temporizador</a>
            </div>
        </div>

        <%= RenderConfig(False) %>

        <h2 class="guest-step-title"><span class="guest-step-num">3</span> ¿Qué quieres trabajar?</h2>
        <div class="guest-groups">
            <asp:Repeater ID="rptGroups" runat="server">
                <ItemTemplate>
                    <a class="guest-group" data-guest-link="<%#: ResolveUrl("~/Guest.aspx?g=" & CStr(Eval("Key"))) %>"
                       href="<%#: OptionUrl("~/Guest.aspx?g=" & CStr(Eval("Key"))) %>" id="group-<%#: Eval("Key") %>">
                        <span class="guest-group-icon"><%# Eval("Icon") %></span>
                        <span class="guest-group-copy">
                            <strong><%#: Eval("Title") %></strong>
                            <span><%#: Eval("Description") %></span>
                            <small><%# Eval("WorkoutCount") %> entrenamientos · <%#: Eval("WorkoutSummary") %></small>
                        </span>
                        <svg class="guest-group-arrow" viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m9.5 5 7 7-7 7"></path></svg>
                    </a>
                </ItemTemplate>
            </asp:Repeater>
        </div>
    </asp:Panel>

    <%-- Paso 2: entrenamientos del grupo, ya adaptados --%>
    <asp:Panel ID="pnlList" runat="server" Visible="false">
        <a class="back-link" href="<%: OptionUrl("~/Guest.aspx") %>">
            <svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m14.5 5-7 7 7 7"></path></svg>
            Otros grupos
        </a>
        <div class="page-head">
            <div>
                <span class="eyebrow">Entrenamientos de prueba</span>
                <h1><asp:Literal ID="litGroupTitle" runat="server" /></h1>
                <p><asp:Literal ID="litGroupDescription" runat="server" /></p>
            </div>
        </div>

        <%= RenderConfig(True) %>

        <div class="guest-grid">
            <asp:Repeater ID="rptWorkouts" runat="server">
                <ItemTemplate>
                    <a class="guest-card" href="<%#: ResolveUrl(CStr(Eval("Url"))) %>" id="guest-<%#: Eval("Key") %>">
                        <span class="eyebrow"><%#: Eval("Level") %></span>
                        <h2><%#: Eval("Title") %></h2>
                        <p><%#: Eval("Focus") %></p>
                        <div class="guest-card-meta">
                            <span class="meta-pill"><strong><%# Eval("EstimatedMinutes") %></strong> min</span>
                            <span class="meta-pill"><strong><%# Eval("ExerciseCount") %></strong> ejercicios</span>
                            <span class="meta-pill"><%#: Eval("EquipmentText") %></span>
                            <%# If(CInt(Eval("TeamExerciseCount")) > 0, "<span class=""meta-pill is-team""><strong>" & Eval("TeamExerciseCount").ToString() & "</strong> " & HttpUtility.HtmlEncode(CStr(Eval("PeopleLabel")).ToLowerInvariant()) & "</span>", "") %>
                        </div>
                        <p class="guest-card-blocks"><%#: Eval("BlockSummary") %></p>
                        <span class="btn btn-accent btn-sm guest-card-cta">Ver entrenamiento</span>
                    </a>
                </ItemTemplate>
            </asp:Repeater>
        </div>
    </asp:Panel>

    <%-- Paso 3: el entrenamiento --%>
    <asp:Panel ID="pnlWorkout" runat="server" Visible="false">
        <a class="back-link" href="<%: BackUrl %>">
            <svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m14.5 5-7 7 7 7"></path></svg>
            <asp:Literal ID="litBack" runat="server" Text="Otros entrenamientos" />
        </a>

        <header class="day-hero">
            <span class="eyebrow"><asp:Literal ID="litLevel" runat="server" /></span>
            <h1><asp:Literal ID="litTitle" runat="server" /></h1>
            <p class="focus"><asp:Literal ID="litFocus" runat="server" /></p>

            <div class="day-meta">
                <span class="meta-pill"><strong><asp:Literal ID="litDuration" runat="server" /></strong> min estimados</span>
                <span class="meta-pill"><strong><asp:Literal ID="litBlocks" runat="server" /></strong> bloques</span>
                <span class="meta-pill"><asp:Literal ID="litEquipment" runat="server" /></span>
                <span class="meta-pill is-team"><asp:Literal ID="litPeople" runat="server" /></span>
            </div>

            <div class="day-actions">
                <button type="button" class="btn btn-accent btn-lg" id="startWorkout">
                    <svg viewBox="0 0 24 24" width="17" height="17" fill="currentColor" aria-hidden="true"><path d="M8 5.2v13.6c0 .8.9 1.3 1.6.9l10.1-6.8a1.1 1.1 0 0 0 0-1.8L9.6 4.3A1.1 1.1 0 0 0 8 5.2z"></path></svg>
                    Comenzar entrenamiento
                </button>
                <a class="btn btn-ghost" href="<%: ResolveUrl("~/Timer.aspx") %>">Solo temporizador</a>
            </div>
        </header>

        <%= RenderConfig(True) %>

        <asp:PlaceHolder ID="phTeamTip" runat="server" Visible="false">
            <p class="guest-team-tip">
                <strong><asp:Literal ID="litTeamTipTitle" runat="server" /></strong>
                Los ejercicios marcados «<asp:Literal ID="litTeamTipLabel" runat="server" />» se hacen a la vez: uno marca el ritmo en voz alta y el resto le sigue. Una sola persona lleva el temporizador.
            </p>
        </asp:PlaceHolder>

        <div class="blocks">
            <asp:Repeater ID="rptBlocks" runat="server">
                <ItemTemplate>
                    <section class="block-card block-<%#: Eval("BlockTypeCss") %>">
                        <header class="block-head">
                            <div class="block-icon"><%# Eval("Icon") %></div>
                            <div>
                                <span class="eyebrow"><%#: Eval("BlockType") %></span>
                                <h2><%#: Eval("Title") %></h2>
                                <p><%#: Eval("MetaText") %></p>
                                <p class="block-gear"><svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M6.5 6.5v11M17.5 6.5v11M3.5 9v6M20.5 9v6M6.5 12h11"></path></svg><%#: Eval("EquipmentNeededText") %></p>
                            </div>
                        </header>
                        <div class="exercise-list">
                            <asp:Repeater ID="rptExercises" runat="server" DataSource='<%# Eval("Exercises") %>'>
                                <ItemTemplate>
                                    <article class="exercise-row">
                                        <div class="ex-index"><%# Container.ItemIndex + 1 %></div>
                                        <div class="ex-main">
                                            <div class="ex-title-row">
                                                <h3><%#: Eval("Name") %></h3>
                                                <a class="ex-yt" href="<%#: Eval("YouTubeShortsUrl") %>" target="_blank" rel="noopener noreferrer" title="Buscar vídeos cortos en YouTube" aria-label="Buscar en YouTube Shorts: <%#: Eval("Name") %>">
                                                    <svg viewBox="0 0 24 24" width="18" height="18" aria-hidden="true"><rect x="2" y="5" width="20" height="14" rx="4" fill="currentColor"></rect><path d="M10 9v6l5-3z" fill="#fff"></path></svg>
                                                </a>
                                            </div>
                                            <p><%#: Eval("Instructions") %></p>
                                            <div class="ex-tags">
                                                <span class="tag"><%#: Eval("Prescription") %></span>
                                                <span class="tag ghost"><%#: Eval("RestText") %></span>
                                                <span class="tag ghost<%# If(TESTOPENCLAUDE.GuestWorkouts.IsTeamExercise(CStr(Eval("Name"))), " is-team", "") %>"><%#: Eval("EquipmentLabel") %></span>
                                            </div>
                                        </div>
                                    </article>
                                </ItemTemplate>
                            </asp:Repeater>
                        </div>
                    </section>
                </ItemTemplate>
            </asp:Repeater>
        </div>
    </asp:Panel>

    <bst:WorkoutPlayer ID="ucPlayer" runat="server" />

    <script>
        <asp:Literal ID="litWorkoutJson" runat="server" />
    </script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/guest-setup.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/voice-clips.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/voice-coach.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/workout-player.js") %>"></script>

</asp:Content>
