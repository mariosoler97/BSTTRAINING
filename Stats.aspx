<%@ Page Title="Estadísticas" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Stats.aspx.vb" Inherits="TESTOPENCLAUDE.StatsPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Estadísticas</span>
            <h1><asp:Literal ID="litTitle" runat="server" /></h1>
            <p><asp:Literal ID="litLead" runat="server" /></p>
        </div>
    </div>

    <div class="filter-bar" role="group" aria-label="Filtros">
        <div class="segmented" aria-label="Quién">
            <asp:Literal ID="litScopeLinks" runat="server" />
        </div>
        <div class="segmented" aria-label="Periodo">
            <asp:Literal ID="litPeriodLinks" runat="server" />
        </div>
    </div>

    <section class="stats-grid" aria-label="Resumen del periodo">
        <article class="stat-card">
            <span class="stat-value"><asp:Literal ID="litSessions" runat="server" /></span>
            <span class="stat-label">Sesiones completadas</span>
        </article>
        <article class="stat-card">
            <span class="stat-value"><asp:Literal ID="litHours" runat="server" /></span>
            <span class="stat-label">Horas entrenadas</span>
        </article>
        <article class="stat-card">
            <span class="stat-value"><asp:Literal ID="litThird" runat="server" /></span>
            <span class="stat-label"><asp:Literal ID="litThirdLabel" runat="server" /></span>
        </article>
        <article class="stat-card">
            <span class="stat-value"><asp:Literal ID="litAverage" runat="server" /></span>
            <span class="stat-label">Minutos por sesión</span>
        </article>
    </section>

    <div class="stats-charts">
        <asp:Panel ID="pnlUsers" runat="server" CssClass="panel chart-panel">
            <div class="panel-head">
                <div>
                    <h2>Usuarios más activos</h2>
                    <p><asp:Literal ID="litUsersNote" runat="server" /></p>
                </div>
            </div>
            <asp:Literal ID="litTopUsers" runat="server" />
        </asp:Panel>

        <section class="panel chart-panel">
            <div class="panel-head">
                <div>
                    <h2>Ejercicios más realizados</h2>
                    <p>Sesiones completadas en las que aparece cada ejercicio (sin calentamiento).</p>
                </div>
            </div>
            <asp:Literal ID="litTopExercises" runat="server" />
        </section>

        <section class="panel chart-panel">
            <div class="panel-head">
                <div>
                    <h2>Sesiones por semana</h2>
                    <p>Últimas 12 semanas. La barra oscura es la semana actual.</p>
                </div>
            </div>
            <asp:Literal ID="litWeekly" runat="server" />
        </section>

        <section class="panel chart-panel">
            <div class="panel-head">
                <div>
                    <h2>Días con más actividad</h2>
                    <p>Sesiones completadas por día de la semana.</p>
                </div>
            </div>
            <asp:Literal ID="litWeekdays" runat="server" />
        </section>

        <section class="panel chart-panel chart-panel-wide">
            <div class="panel-head">
                <div>
                    <h2>Trabajo por tipo</h2>
                    <p>Series programadas en las sesiones completadas, por tipo de ejercicio.</p>
                </div>
            </div>
            <asp:Literal ID="litCategories" runat="server" />
        </section>
    </div>

</asp:Content>
