<%@ Page Title="Entrenamiento" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Day.aspx.vb" Inherits="TESTOPENCLAUDE.Day" %>
<%@ Register TagPrefix="bst" TagName="WorkoutPlayer" Src="~/Controls/WorkoutPlayer.ascx" %>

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
            <div class="day-hero-top">
                <span class="eyebrow"><asp:Literal ID="litDayEyebrow" runat="server" /></span>
                <%-- 0.151: individual o en pareja (day-pair.js). --%>
                <div class="day-hero-tools">
                <% If HasBlocks Then %>
                <button type="button" class="pair-open day-save" data-fav-day="<%= DayId %>" data-day-title="<%: DayTitle %>" data-saved="<%= If(IsFavoriteDay, "1", "0") %>" title="Guardar el entrenamiento entero en tus favoritos o quitarlo">
                    <svg viewBox="0 0 24 24" width="17" height="17" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" aria-hidden="true"><path d="m12 3.2 2.7 5.6 6.1.8-4.5 4.2 1.1 6.1-5.4-3-5.4 3 1.1-6.1-4.5-4.2 6.1-.8z"></path></svg>
                    <span data-fav-label aria-live="polite"><%= If(IsFavoriteDay, "Día guardado", "Guardar día") %></span>
                </button>
                <% End If %>
                <asp:PlaceHolder ID="phPair" runat="server" Visible="false">
                    <button type="button" class="pair-open<%= If(IsPair, " is-pair", "") %>" data-pair-open data-day-id="<%= DayId %>" aria-haspopup="dialog" title="Entrenar solo o en pareja">
                        <svg viewBox="0 0 24 24" width="17" height="17" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="9" cy="8" r="3"></circle><path d="M3.5 19c0-3 2.5-5.2 5.5-5.2s5.5 2.2 5.5 5.2"></path><% If IsPair Then %><path d="M16 5.2a3 3 0 0 1 0 5.6M17.5 14.2c1.8.7 3 2.4 3 4.8"></path><% End If %></svg>
                        <span><%= If(IsPair, "En pareja", "Individual") %></span>
                        <svg viewBox="0 0 24 24" width="17" height="17" fill="currentColor" aria-hidden="true"><circle cx="5" cy="12" r="1.9"></circle><circle cx="12" cy="12" r="1.9"></circle><circle cx="19" cy="12" r="1.9"></circle></svg>
                    </button>
                </asp:PlaceHolder>
                </div>
            </div>
            <%-- 0.160: el nombre se cambia al pulsarlo (day-edit.js). 0.164: guardar el día entero va arriba, con texto (favorite-days.js). --%>
            <div class="day-title-row">
                <h1><% If CanEditExercises Then %><button type="button" class="block-rename" data-rename-day="<%= DayId %>" data-day-title="<%: DayTitle %>" title="Cambiar el nombre del entrenamiento"><span><asp:Literal ID="litDayTitle" runat="server" /></span><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 20h4l10.5-10.5a2.1 2.1 0 0 0-4-4L4 16v4z"></path><path d="m13.5 6.5 4 4"></path></svg><span class="visually-hidden">: cambiar el nombre</span></button><% Else %><%: DayTitle %><% End If %></h1>
            </div>
            <p class="focus"><asp:Literal ID="litDayFocus" runat="server" /></p>

            <div class="day-meta">
                <span class="meta-pill"><strong><asp:Literal ID="litDayDuration" runat="server" /></strong> min estimados</span>
                <span class="meta-pill"><strong><asp:Literal ID="litDayBlocks" runat="server" /></strong> bloques</span>
                <span class="meta-pill"><asp:Literal ID="litDayEquipment" runat="server" /></span>
                <asp:Panel ID="pnlBoxingPill" runat="server" Visible="false" CssClass="meta-pill">
                    <strong>Boxeo</strong> incluido
                </asp:Panel>
            </div>

            <div class="day-actions">
                <%-- 0.137: seguir la última sesión si se cerró sin hacerlo todo (workout-player.js). --%>
                <asp:PlaceHolder ID="phResume" runat="server" Visible="false">
                    <button type="button" class="btn btn-accent btn-lg" id="resumeWorkout">
                        <svg viewBox="0 0 24 24" width="17" height="17" fill="currentColor" aria-hidden="true"><path d="M8 5.2v13.6c0 .8.9 1.3 1.6.9l10.1-6.8a1.1 1.1 0 0 0 0-1.8L9.6 4.3A1.1 1.1 0 0 0 8 5.2z"></path></svg>
                        Reanudar
                    </button>
                </asp:PlaceHolder>
                <asp:Panel ID="pnlStart" runat="server" Visible="false">
                    <button type="button" class="btn <%= If(phResume.Visible, "btn-ghost", "btn-accent btn-lg") %>" id="startWorkout" data-day-id="<%= DayId %>">
                        <svg viewBox="0 0 24 24" width="17" height="17" fill="currentColor" aria-hidden="true"><path d="M8 5.2v13.6c0 .8.9 1.3 1.6.9l10.1-6.8a1.1 1.1 0 0 0 0-1.8L9.6 4.3A1.1 1.1 0 0 0 8 5.2z"></path></svg>
                        <%: StartText %>
                    </button>
                </asp:Panel>
                <button type="button" class="btn btn-ghost more-btn" data-more-open aria-haspopup="dialog" aria-label="Más opciones"><svg viewBox="0 0 24 24" width="18" height="18" fill="currentColor" aria-hidden="true"><circle cx="5" cy="12" r="1.9"></circle><circle cx="12" cy="12" r="1.9"></circle><circle cx="19" cy="12" r="1.9"></circle></svg></button>
                <%-- 0.130: en el móvil es una ventana; en escritorio, los botones a la vista (.more-dialog). --%>
                <dialog class="more-dialog" aria-label="Opciones del entrenamiento">
                <div class="more-list">
                <h2 class="more-title">Opciones del entrenamiento</h2>
                <asp:PlaceHolder ID="phCopy" runat="server" Visible="false">
                    <button type="button" class="btn btn-ghost" data-day-copy data-day-id="<%= DayId %>" data-day-date="<%: DayDateParam %>" data-day-title="<%: DayTitle %>">
                        <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="8" y="8" width="12" height="12" rx="2.5"></rect><path d="M16 8V6a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2h2"></path></svg>
                        Copiar a otro día
                    </button>
                </asp:PlaceHolder>
                <asp:PlaceHolder ID="phReschedule" runat="server" Visible="false">
                    <button type="button" class="btn btn-ghost" data-day-move data-day-id="<%= DayId %>" data-day-date="<%: DayDateParam %>" data-day-title="<%: DayTitle %>">
                        <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="3.5" y="5" width="17" height="15" rx="2.5"></rect><path d="M3.5 9.5h17M8 3v4M16 3v4M10 15h6m-2-2 2 2-2 2"></path></svg>
                        Mover a otro día
                    </button>
                    <asp:PlaceHolder ID="phSuspend" runat="server">
                        <button type="button" class="btn btn-ghost" data-day-suspend="1" data-day-id="<%= DayId %>" data-day-title="<%: DayTitle %>">Suspender</button>
                    </asp:PlaceHolder>
                    <button type="button" class="btn btn-ghost btn-danger-ghost" data-day-delete data-day-id="<%= DayId %>" data-day-title="<%: DayTitle %>">
                        <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 7h16M10 11v6M14 11v6M6 7l1 12a2 2 0 0 0 2 2h6a2 2 0 0 0 2-2l1-12M9 7V4h6v3"></path></svg>
                        Eliminar
                    </button>
                </asp:PlaceHolder>
                <a class="btn btn-ghost" href="<%: ResolveUrl("~/Calendar.aspx") %>">Ver calendario</a>
                <button type="button" class="btn btn-ghost more-close" data-more-close>Cerrar</button>
                </div>
                </dialog>
            </div>

            <asp:Panel ID="pnlSuspended" runat="server" Visible="false" CssClass="suspended-banner">
                <span><strong>Entrenamiento suspendido.</strong> No cuenta como pendiente. Si al final lo haces, reactívalo.</span>
                <button type="button" class="btn btn-accent btn-sm" data-day-suspend="0" data-day-id="<%= DayId %>" data-day-title="<%: DayTitle %>">Reactivar</button>
            </asp:Panel>

            <asp:Panel ID="pnlClubEvent" runat="server" Visible="false" CssClass="form-message is-visible is-warning club-event-warning">
                <asp:Literal ID="litClubEvent" runat="server" />
            </asp:Panel>

            <asp:Panel ID="pnlCompleted" runat="server" Visible="false" CssClass="completed-banner">
                <span class="check">
                    <svg viewBox="0 0 24 24" width="13" height="13" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m5 12.5 4.4 4.4L19 7.5"></path></svg>
                </span>
                <span class="completed-text"><asp:Literal ID="litCompletedText" runat="server" /></span>
                <%-- 0.149: abre el resumen por la valoración (calendar-day.js). --%>
                <button type="button" class="btn btn-ghost btn-sm" data-day-summary="<%= DayId %>" data-day-title="<%: DayTitle %>" data-day-rate><%: RateText %></button>
            </asp:Panel>
        </header>

        <%-- 0.145: en el móvil, «Comenzar» o «Reanudar» fijo abajo cuando el de arriba ya no se ve (day-actions.js). --%>
        <% If phResume.Visible OrElse (pnlStart.Visible AndAlso Not pnlCompleted.Visible) Then %>
        <div class="sticky-cta" data-sticky-start hidden>
            <button type="button" class="btn btn-accent btn-lg">
                <svg viewBox="0 0 24 24" width="17" height="17" fill="currentColor" aria-hidden="true"><path d="M8 5.2v13.6c0 .8.9 1.3 1.6.9l10.1-6.8a1.1 1.1 0 0 0 0-1.8L9.6 4.3A1.1 1.1 0 0 0 8 5.2z"></path></svg>
                <%: If(phResume.Visible, "Reanudar", StartText) %>
            </button>
        </div>
        <% End If %>

        <asp:Panel ID="pnlRest" runat="server" Visible="false" CssClass="rest-day-panel">
            <span class="eyebrow">Recuperación</span>
            <h2>Hoy toca descansar</h2>
            <p><asp:Literal ID="litRestText" runat="server" /></p>
            <p class="fine-print">Puedes caminar, moverte suave o hacer estiramientos. El descanso forma parte del plan.</p>
        </asp:Panel>

        <asp:Panel ID="pnlBlocks" runat="server" Visible="false" CssClass="blocks">
            <% If Not HasBlocks Then %>
            <div class="day-empty">
                <strong>Este entrenamiento está vacío</strong>
                <p>Añade el primer bloque: elige uno de tus favoritos o crea uno con los ejercicios que quieras. Para cambiar el nombre del entrenamiento, púlsalo.</p>
            </div>
            <% Else %>
            <%-- 0.154: cuenta atrás antes del primer bloque (day-edit.js → SetStartRest). --%>
            <div class="block-rest">
                <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="13" r="8"></circle><path d="M12 9v4l2.5 2.5M9.5 2.5h5"></path></svg>
                <% If CanEditExercises Then %>
                <label class="block-rest-label" for="startRest">Antes de empezar</label>
                <select id="startRest" class="form-select form-select-sm block-rest-select" data-start-rest="<%= DayId %>"><%= BlockRestOptionsHtml(StartRestSeconds, "Sin espera") %></select>
                <% Else %>
                <span class="block-rest-label">Antes de empezar</span>
                <strong class="block-rest-value"><%: StartRestText %></strong>
                <% End If %>
                <%= PrepMessageHtml(0) %>
            </div>
            <% End If %>
            <asp:Repeater ID="rptBlocks" runat="server">
                <ItemTemplate>
                    <section class="block-card block-<%#: Eval("BlockTypeCss") %>">
                        <header class="block-head">
                            <div class="block-icon"><%# Eval("Icon") %></div>
                            <div>
                                <span class="eyebrow"><%#: Eval("BlockType") %></span>
                                <asp:PlaceHolder runat="server" Visible='<%# CanEditExercises %>'>
                                    <h2><button type="button" class="block-rename" data-rename-block="<%# Eval("BlockId") %>" data-block-title="<%#: Eval("Title") %>" data-block-mask="<%# BlockEquipmentMask(Container.DataItem) %>" title="Cambiar el nombre y el material del bloque"><span><%#: Eval("ShownTitle") %></span><svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 20h4l10.5-10.5a2.1 2.1 0 0 0-4-4L4 16v4z"></path><path d="m13.5 6.5 4 4"></path></svg><span class="visually-hidden">: cambiar el nombre y el material</span></button></h2>
                                </asp:PlaceHolder>
                                <asp:PlaceHolder runat="server" Visible='<%# Not CanEditExercises %>'>
                                    <h2><%#: Eval("ShownTitle") %></h2>
                                </asp:PlaceHolder>
                                <p><%#: Eval("MetaText") %></p>
                                <p class="block-gear">Material: <%# GearIcons(Eval("ShownEquipment")) %></p>
                            </div>
                            <%-- 0.136: guarda el bloque entero en favoritos (también en días hechos: no cambia el entrenamiento). --%>
                            <button type="button" class="block-star" data-fav-block="<%# Eval("BlockId") %>" data-fav-key="<%# FavoriteKey(Container.DataItem) %>" data-block-title="<%#: Eval("Title") %>"
                                    aria-pressed="<%# If(IsFavorite(Container.DataItem), "true", "false") %>" aria-label="Bloque favorito: <%#: Eval("Title") %>" title="Guardar en favoritos o quitarlo">
                                <svg viewBox="0 0 24 24" width="24" height="24" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" aria-hidden="true"><path d="m12 3.2 2.7 5.6 6.1.8-4.5 4.2 1.1 6.1-5.4-3-5.4 3 1.1-6.1-4.5-4.2 6.1-.8z"></path></svg>
                            </button>
                            <asp:PlaceHolder runat="server" Visible='<%# CanDeleteBlocks %>'>
                                <button type="button" class="block-star block-delete" data-delete-block="<%# Eval("BlockId") %>" data-block-title="<%#: Eval("Title") %>"
                                        aria-label="Eliminar bloque: <%#: Eval("Title") %>" title="Eliminar el bloque">
                                    <svg viewBox="0 0 24 24" width="22" height="22" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 7h16M9.5 7V4.5h5V7M6.5 7l.8 12.5h9.4L17.5 7M10 11v5M14 11v5"></path></svg>
                                </button>
                            </asp:PlaceHolder>
                        </header>
                        <div class="exercise-list">
                            <asp:Repeater ID="rptExercises" runat="server" DataSource='<%# Eval("Exercises") %>'>
                                <ItemTemplate>
                                    <article class="exercise-row">
                                        <asp:PlaceHolder runat="server" Visible='<%# Not CanEditExercises %>'>
                                            <div class="ex-index"><%# Container.ItemIndex + 1 %></div>
                                        </asp:PlaceHolder>
                                        <asp:PlaceHolder runat="server" Visible='<%# CanEditExercises %>'>
                                            <button type="button" class="ex-index ex-drag" data-drag-ex="<%# Eval("TrainingExerciseId") %>" data-ex-name="<%#: Eval("ShownName") %>"
                                                    title="Arrastra para cambiar el orden" aria-label="Cambiar el orden de <%#: Eval("ShownName") %>: arrastra o usa las flechas arriba y abajo">
                                                <svg class="ex-drag-grip" viewBox="0 0 10 16" width="8" height="13" fill="currentColor" aria-hidden="true"><circle cx="2.5" cy="3" r="1.4"></circle><circle cx="7.5" cy="3" r="1.4"></circle><circle cx="2.5" cy="8" r="1.4"></circle><circle cx="7.5" cy="8" r="1.4"></circle><circle cx="2.5" cy="13" r="1.4"></circle><circle cx="7.5" cy="13" r="1.4"></circle></svg>
                                                <span data-drag-number><%# Container.ItemIndex + 1 %></span>
                                            </button>
                                        </asp:PlaceHolder>
                                        <div class="ex-main">
                                            <div class="ex-title-row">
                                                <h3><%#: Eval("ShownName") %></h3>
                                                <a class="ex-yt" href="<%#: Eval("YouTubeShortsUrl") %>" target="_blank" rel="noopener noreferrer" title="Buscar vídeos cortos en YouTube" aria-label="Buscar en YouTube Shorts: <%#: Eval("ShownName") %>">
                                                    <svg viewBox="0 0 24 24" width="18" height="18" aria-hidden="true"><rect x="2" y="5" width="20" height="14" rx="4" fill="currentColor"></rect><path d="M10 9v6l5-3z" fill="#fff"></path></svg>
                                                </a>
                                                <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasAnimation")) AndAlso Not CanEditExercises %>'>
                                                    <button type="button" class="ex-media-eye" data-media="<%#: Eval("ImageUrl") %>" data-model="<%#: Eval("Model3D") %>" data-media-title="<%#: Eval("ShownName") %>" title="Ver la animación" aria-label="Ver la animación de <%#: Eval("ShownName") %>">
                                                        <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M2 12s3.6-6.5 10-6.5S22 12 22 12s-3.6 6.5-10 6.5S2 12 2 12z"></path><circle cx="12" cy="12" r="3"></circle></svg>
                                                    </button>
                                                </asp:PlaceHolder>
                                                <asp:PlaceHolder runat="server" Visible='<%# CanEditExercises %>'>
                                                <%-- 0.143: en el móvil, detrás de «⋯»; en escritorio, los botones a la vista (.more-dialog). --%>
                                                <button type="button" class="more-btn ex-more" data-more-open aria-haspopup="dialog" aria-label="Opciones de <%#: Eval("ShownName") %>"><svg viewBox="0 0 24 24" width="18" height="18" fill="currentColor" aria-hidden="true"><circle cx="5" cy="12" r="1.9"></circle><circle cx="12" cy="12" r="1.9"></circle><circle cx="19" cy="12" r="1.9"></circle></svg></button>
                                                <dialog class="more-dialog" aria-label="Opciones de <%#: Eval("ShownName") %>">
                                                <div class="more-list">
                                                <h2 class="more-title"><%#: Eval("ShownName") %></h2>
                                                <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasAnimation")) %>'>
                                                    <button type="button" class="ex-media-eye" data-media="<%#: Eval("ImageUrl") %>" data-model="<%#: Eval("Model3D") %>" data-media-title="<%#: Eval("ShownName") %>" title="Ver la animación" aria-label="Ver la animación de <%#: Eval("ShownName") %>">
                                                        <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M2 12s3.6-6.5 10-6.5S22 12 22 12s-3.6 6.5-10 6.5S2 12 2 12z"></path><circle cx="12" cy="12" r="3"></circle></svg>
                                                        <span class="ex-btn-text">Ver la animación</span>
                                                    </button>
                                                </asp:PlaceHolder>
                                                <button type="button" class="ex-swap" data-swap="<%# Eval("TrainingExerciseId") %>" data-swap-name="<%#: Eval("ShownName") %>" title="Cambiar por otro ejercicio equivalente">
                                                    <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M7 7h11l-3-3M17 17H6l3 3"></path></svg>
                                                    <span class="ex-btn-text">Cambiar</span>
                                                </button>
                                                    <button type="button" class="ex-swap ex-edit" data-edit-ex="<%# Eval("TrainingExerciseId") %>" data-ex-name="<%#: Eval("ShownName") %>"
                                                            data-ex-timed='<%# If(CBool(Eval("IsTimed")), "1", "0") %>' data-ex-sets="<%# Eval("Sets") %>"
                                                            data-ex-amount="<%# If(CBool(Eval("IsTimed")), Eval("Seconds"), Eval("Reps")) %>" data-ex-rest="<%# Eval("RestSeconds") %>" data-ex-cap="<%# If(CBool(Eval("HasTimeCap")), Eval("TimeCapSeconds"), 0) %>"
                                                            title="Cambiar series, repeticiones, descanso o tiempo límite">
                                                        <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 20h4l10.5-10.5a2.1 2.1 0 0 0-4-4L4 16v4z"></path><path d="m13.5 6.5 4 4"></path></svg>
                                                        <span class="ex-btn-text">Editar</span>
                                                    </button>
                                                    <button type="button" class="ex-swap ex-remove" data-remove-ex="<%# Eval("TrainingExerciseId") %>" data-ex-name="<%#: Eval("ShownName") %>"
                                                            title="Quitar este ejercicio del entrenamiento" aria-label="Quitar <%#: Eval("ShownName") %> del entrenamiento">
                                                        <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3"></path></svg>
                                                        <span class="ex-btn-text">Quitar</span>
                                                    </button>
                                                <button type="button" class="btn btn-ghost more-close" data-more-close>Cerrar</button>
                                                </div>
                                                </dialog>
                                                </asp:PlaceHolder>
                                            </div>
                                            <p><%#: Eval("ShownInstructions") %></p>

                                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasVideoLink")) %>'>
                                                <a class="ex-media-link" href="<%#: Eval("MediaUrl") %>" target="_blank" rel="noopener noreferrer">
                                                    <svg viewBox="0 0 24 24" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M8 5.2v13.6c0 .8.9 1.3 1.6.9l10.1-6.8a1.1 1.1 0 0 0 0-1.8L9.6 4.3A1.1 1.1 0 0 0 8 5.2z"></path></svg>
                                                    Ver cómo se hace
                                                </a>
                                            </asp:PlaceHolder>
                                            <div class="ex-tags">
                                                <span class="tag"><%#: Eval("Prescription") %></span>
                                                <%# PairTag(Container.DataItem) %>
                                                <span class="tag ghost<%# If(CBool(Eval("HasTimeCap")), " is-cap", "") %>"><%#: Eval("RestText") %></span>
                                                <span class="tag ghost"><%# GearIcons(Eval("ShownEquipment")) %></span>
                                            </div>
                                        </div>
                                    </article>
                                </ItemTemplate>
                            </asp:Repeater>
                        </div>
                        <asp:PlaceHolder runat="server" Visible='<%# CanEditExercises %>'>
                            <button type="button" class="block-add" data-add-block="<%# Eval("BlockId") %>" data-block-title="<%#: Eval("Title") %>">
                                <svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" aria-hidden="true"><path d="M12 5v14M5 12h14"></path></svg>
                                Añadir ejercicio
                            </button>
                        </asp:PlaceHolder>
                    </section>
                    <asp:PlaceHolder runat="server" Visible='<%# HasNextBlock(Container.ItemIndex) %>'>
                        <div class="block-rest">
                            <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="13" r="8"></circle><path d="M12 9v4l2.5 2.5M9.5 2.5h5"></path></svg>
                            <span class="block-rest-label">Descanso<span class="block-rest-more"> entre bloques</span></span>
                            <asp:PlaceHolder runat="server" Visible='<%# CanEditExercises %>'>
                                <label class="visually-hidden" for="blockRest<%# Eval("BlockId") %>">Descanso después de «<%#: Eval("ShownTitle") %>»</label>
                                <select id="blockRest<%# Eval("BlockId") %>" class="form-select form-select-sm block-rest-select" data-block-rest="<%# Eval("BlockId") %>"><%# BlockRestOptionsHtml(CInt(Eval("RestAfterSeconds"))) %></select>
                            </asp:PlaceHolder>
                            <asp:PlaceHolder runat="server" Visible='<%# Not CanEditExercises %>'>
                                <strong class="block-rest-value"><%#: Eval("RestAfterText") %></strong>
                            </asp:PlaceHolder>
                            <%# PrepMessageHtml(Container.ItemIndex + 1) %>
                        </div>
                    </asp:PlaceHolder>
                </ItemTemplate>
            </asp:Repeater>
            <%-- 0.119: bloque nuevo al final, con el material elegido (day-edit.js → GetNewBlockCatalog / AddBlock). --%>
            <asp:PlaceHolder ID="phAddNewBlock" runat="server" Visible="false">
                <button type="button" class="new-block-btn" data-new-block="<%= DayId %>" data-week-mask="<%= WeekEquipmentMask %>" data-has-favorites="<%= If(HasFavorites, "1", "0") %>" data-equipment="<%: NewBlockEquipmentJson %>">
                    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="3.5" y="3.5" width="17" height="17" rx="3"></rect><path d="M12 8v8M8 12h8"></path></svg>
                    Añadir bloque
                </button>
            </asp:PlaceHolder>
        </asp:Panel>
    </asp:Panel>

    <asp:PlaceHolder ID="phPairDialog" runat="server" Visible="false">
        <dialog class="day-move-dialog pair-dialog" data-pair-dialog aria-labelledby="pairTitle">
            <div class="day-move-form">
                <h2 class="day-move-title" id="pairTitle">¿Quién entrena?</h2>
                <div class="pair-options" role="radiogroup" aria-labelledby="pairTitle">
                    <label class="pair-option"><input type="radio" name="pairMode" value="1" <%= If(IsPair, "", "checked") %> /><strong>Individual</strong><span>Una persona</span></label>
                    <label class="pair-option"><input type="radio" name="pairMode" value="2" <%= If(IsPair, "checked", "") %> /><strong>En pareja</strong><span>Dos personas</span></label>
                </div>
                <div class="pair-gear" data-pair-gear <%= If(IsPair, "", "hidden") %>>
                    <asp:Literal ID="litPairGear" runat="server" />
                    <ul class="pair-legend">
                        <li><span class="tag tag-pair is-sync"><span class="pair-short">S</span> Synchro</span> Los dos a la vez, cada uno con su material.</li>
                        <li><span class="tag tag-pair is-turns"><span class="pair-short">1-1</span> I go, you go</span> Primero uno, luego el otro. Siempre por repeticiones.</li>
                    </ul>
                </div>
                <div class="day-move-actions">
                    <button type="button" class="btn btn-ghost" data-pair-close>Cancelar</button>
                    <button type="button" class="btn btn-accent" data-pair-save>Guardar</button>
                </div>
            </div>
        </dialog>
    </asp:PlaceHolder>

    <bst:WorkoutPlayer ID="ucPlayer" runat="server" />

    <div class="modal fade swap-modal" id="swapModal" tabindex="-1" aria-labelledby="swapModalTitle" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered modal-dialog-scrollable">
            <div class="modal-content">
                <div class="modal-header">
                    <div>
                        <span class="eyebrow">Cambiar ejercicio</span>
                        <h2 class="modal-title" id="swapModalTitle">Elige una alternativa</h2>
                        <p class="swap-current" id="swapCurrent"></p>
                    </div>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Cerrar"></button>
                </div>
                <%-- 0.172: fuera de .modal-body para que no se vaya al desplazar la lista. --%>
                <div class="swap-search" id="swapSearchBox" hidden>
                    <label class="visually-hidden" for="swapSearch">Buscar ejercicio</label>
                    <input type="search" id="swapSearch" class="form-control" placeholder="Buscar ejercicio" autocomplete="off" />
                </div>
                <div class="modal-body">
                    <p class="swap-state" id="swapState" aria-live="polite">Cargando alternativas…</p>
                    <div class="swap-list" id="swapList"></div>
                </div>
            </div>
        </div>
    </div>

    <script>
        <asp:Literal ID="litWorkoutJson" runat="server" />
    </script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/day-swap.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/day-actions.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/calendar-day.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/day-edit.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/favorite-days.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/day-pair.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/exercise-3d.js") %>" data-player="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/exercise-3d-player.js") %>"
            data-models="<%: ResolveUrl("~/Content/ejercicios-3d") %>" data-body="<%: Body3D %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/media-viewer.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/voice-clips.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/voice-coach.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/workout-player.js") %>"></script>

</asp:Content>
