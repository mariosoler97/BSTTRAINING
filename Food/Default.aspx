<%@ Page Title="Diario" Language="VB" MasterPageFile="~/Food/Food.Master" AutoEventWireup="true" CodeBehind="Default.aspx.vb" Inherits="TESTOPENCLAUDE.FoodDiaryPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
<div class="ft-diary<%= If(IsCheat, " is-cheat", "") %>" data-ft-diary data-day="<%: DayKey %>" data-default-meal="<%= DefaultMeal %>" data-open-add="<%= If(OpenAdd, "1", "0") %>">

    <%-- En el ordenador (0.133), el día y su resumen se quedan fijos a la izquierda y las comidas van a la derecha. --%>
    <div class="ft-diary-side">
    <div class="ft-daybar">
        <% If DayUrl(-1).Length > 0 Then %><a class="ft-round-btn" href="<%: DayUrl(-1) %>" aria-label="Día anterior"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M14.5 5.5 8 12l6.5 6.5"></path></svg></a><% Else %><span class="ft-round-btn is-disabled"></span><% End If %>
        <a class="ft-daybar-title" href="<%: CalendarUrl %>" title="Abrir el calendario">
            <h1><%: DayTitle %></h1>
            <span><%: DaySubtitle %></span>
        </a>
        <% If DayUrl(1).Length > 0 Then %><a class="ft-round-btn" href="<%: DayUrl(1) %>" aria-label="Día siguiente"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9.5 5.5 16 12l-6.5 6.5"></path></svg></a><% Else %><span class="ft-round-btn is-disabled"></span><% End If %>
    </div>
    <% If Not IsToday Then %><p class="ft-center"><a class="ft-chip" href="<%: ResolveUrl("~/Food/Default.aspx") %>">Volver a hoy</a></p><% End If %>

    <% If IsCheat Then %>
    <%-- Cheat day (0.105): cuenta como FoodService.CheatDayKcal, sin macros; se puede quitar. --%>
    <section class="ft-card ft-summary ft-cheat<%= If(IsOver, " is-over", "") %>" aria-label="Resumen del día: cheat day">
        <img class="ft-cheat-cat" src="<%: CheatCatUrl %>" alt="El gato, feliz encima de una montaña de sushi" width="132" height="132" />
        <div class="ft-cheat-text">
            <span class="ft-cheat-badge">Cheat day</span>
            <strong><%: Kcal(TESTOPENCLAUDE.FoodService.CheatDayKcal) %> <small>kcal</small></strong>
            <span>Sin macros: ¡a disfrutar!</span>
            <span class="ft-cheat-left"><%: If(IsOver, "Te has pasado " & Kcal(-Remaining) & " kcal", "Te quedan " & Kcal(Remaining) & " kcal") %></span>
        </div>
        <dl class="ft-equation">
            <div><dt>Objetivo</dt><dd><%: Kcal(Goal.DailyKcal) %></dd></div>
            <div class="is-minus"><dt>Cheat day</dt><dd><%: Kcal(ConsumedKcal) %></dd></div>
            <div class="is-plus"><dt>Ejercicio</dt><dd><%: Kcal(ExerciseKcal) %></dd></div>
        </dl>
        <div class="ft-cheat-actions">
            <button type="button" class="ft-btn ft-btn-link" data-ft-cheat-off>Quitar cheat day</button>
        </div>
    </section>
    <% Else %>
    <section class="ft-card ft-summary<%= If(IsOver, " is-over", "") %>" aria-label="Resumen del día">
        <div class="ft-ring" role="img" aria-label="<%: If(IsOver, "Te has pasado " & Kcal(-Remaining) & " kcal", "Te quedan " & Kcal(Remaining) & " kcal") %>">
            <svg viewBox="0 0 120 120" aria-hidden="true">
                <circle class="ft-ring-track" cx="60" cy="60" r="52"></circle>
                <circle class="ft-ring-value" cx="60" cy="60" r="52" stroke-dasharray="<%= RingDash(52) %>"></circle>
            </svg>
            <div class="ft-ring-text">
                <strong><%: Kcal(Math.Abs(Remaining)) %></strong>
                <span><%: If(IsOver, "de más", "restantes") %></span>
            </div>
            <%-- El gato reacciona al día (0.110): contento, preocupado si te pasas, dormido si no hay nada. --%>
            <span class="ft-ring-cat is-<%: CatMood %>" title="<%: CatMoodText %>"><% If CatMood = "sleepy" Then %><span class="ft-sprite ft-sprite-sleep" style="background-image: url('<%: AnimUrl("sleep") %>')"></span><% Else %><img src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Content/Images/food-cat-" & CatMood & ".png") %>" alt="" width="46" height="46" /><% End If %></span>
        </div>
        <div class="ft-macros" aria-label="Macros del día">
            <div class="ft-macro ft-macro-protein">
                <div class="ft-macro-head"><span>Proteínas</span><span><strong><%: Macro(Totals.Protein) %></strong> / <%: Goal.ProteinGrams %> g</span></div>
                <div class="ft-bar"><span style="width:<%= Percent(Totals.Protein, Goal.ProteinGrams) %>%"></span></div>
            </div>
            <div class="ft-macro ft-macro-carbs">
                <div class="ft-macro-head"><span>Hidratos</span><span><strong><%: Macro(Totals.Carbs) %></strong> / <%: Goal.CarbsGrams %> g</span></div>
                <div class="ft-bar"><span style="width:<%= Percent(Totals.Carbs, Goal.CarbsGrams) %>%"></span></div>
            </div>
            <div class="ft-macro ft-macro-fat">
                <div class="ft-macro-head"><span>Grasas</span><span><strong><%: Macro(Totals.Fat) %></strong> / <%: Goal.FatGrams %> g</span></div>
                <div class="ft-bar"><span style="width:<%= Percent(Totals.Fat, Goal.FatGrams) %>%"></span></div>
            </div>
        </div>
        <% If Totals.ExtrasCount > 0 Then %>
        <%-- Fibra, azúcares y sal del día (0.114) frente a las referencias habituales (EFSA / OMS). --%>
        <div class="ft-extras-day" aria-label="Fibra, azúcares y sal del día">
            <span class="<%= If(Totals.Fiber >= FiberGoal, "is-good", "") %>" title="Se recomiendan al menos <%: FiberGoal %> g de fibra al día">Fibra <strong><%: Macro(Totals.Fiber) %></strong> / <%: FiberGoal %> g</span>
            <span class="<%= If(Totals.Sugar > SugarLimit, "is-high", "") %>" title="Mejor no pasar de unos <%: SugarLimit %> g de azúcares al día">Azúcares <strong><%: Macro(Totals.Sugar) %></strong> / <%: SugarLimit %> g</span>
            <span class="<%= If(Totals.Salt > SaltLimit, "is-high", "") %>" title="Mejor no pasar de <%: SaltLimit %> g de sal al día">Sal <strong><%: SaltText(Totals.Salt) %></strong> / <%: SaltLimit %> g</span>
        </div>
        <% If Totals.ExtrasCount < Totals.EntryCount Then %><p class="ft-hint ft-extras-note">Con datos de <%: Totals.ExtrasCount %> de <%: Totals.EntryCount %> alimentos.</p><% End If %>
        <% End If %>
        <dl class="ft-equation">
            <div><dt>Objetivo</dt><dd><%: Kcal(Goal.DailyKcal) %></dd></div>
            <div class="is-minus"><dt>Comida</dt><dd><%: Kcal(Totals.Kcal) %></dd></div>
            <div class="is-plus<%= If(Goal.SubtractExercise, "", " is-off") %>"><dt>Ejercicio</dt><dd><%: Kcal(ExerciseKcal) %></dd></div>
        </dl>
        <% If Goal.IsDefault Then %>
        <p class="ft-hint">Objetivo calculado con tu perfil. <a href="<%: ResolveUrl("~/Food/Goals.aspx") %>">Ajústalo a tu medida</a>.</p>
        <% ElseIf Not Goal.SubtractExercise AndAlso ExerciseKcal > 0 Then %>
        <p class="ft-hint">El ejercicio no se suma a tu objetivo (lo puedes cambiar en <a href="<%: ResolveUrl("~/Food/Goals.aspx") %>">Objetivos</a>).</p>
        <% End If %>
        <div class="ft-cheat-actions">
            <button type="button" class="ft-btn ft-btn-link ft-cheat-on" data-ft-cheat-open>
                <img src="<%: CheatCatUrl %>" alt="" width="26" height="26" /> Marcar como cheat day
            </button>
        </div>
    </section>
    <% End If %>
    </div>

    <div class="ft-diary-main">
    <% If IsCheat Then %>
    <p class="ft-card ft-cheat-note">Es cheat day: no se pueden añadir comidas.<%: If(Entries.Count > 0, " Lo que ya habías apuntado se guarda, pero no cuenta; vuelve a contar si quitas el cheat day.", "") %></p>
    <% End If %>
    <% If WeekTips.Count > 0 Then %>
    <%-- Resumen de la semana (0.127): el domingo, la que acaba; el lunes, la pasada. Plegado para no tapar las comidas. --%>
    <details class="ft-card ft-week-tips">
        <summary>
            <span class="ft-week-tips-head"><strong><%: If(WeekIsPast, "Tu semana pasada", "Tu semana") %></strong><span><%: WeekSummary.DaysOnTarget %> de <%: WeekSummary.LoggedDays %> días en tu objetivo · <%: Kcal(WeekSummary.AverageKcal) %> kcal de media</span></span>
            <em><%: WeekTips.Count %> <%: If(WeekTips.Count = 1, "consejo", "consejos") %></em>
        </summary>
        <ul class="ft-tips-list">
            <% For Each tip In WeekTips %>
            <li class="ft-tip is-<%: tip.Kind %>"><span class="ft-tip-icon" aria-hidden="true"><%: tip.Icon %></span><span><%: tip.Text %><% If tip.Idea <> "" Then %> <em><%: tip.Idea %></em><% End If %></span></li>
            <% Next %>
        </ul>
        <a class="ft-week-tips-more" href="<%: ResolveUrl("~/Food/Calendar.aspx") %>">Ver el calendario</a>
    </details>
    <% End If %>
    <% For Each meal In TESTOPENCLAUDE.FoodMeals.All %>
    <% If IsCheat AndAlso EntriesOf(meal).Count = 0 Then Continue For %>
    <section class="ft-card ft-meal" id="meal-<%= meal %>">
        <header class="ft-meal-head">
            <img class="ft-meal-icon" src="<%: TESTOPENCLAUDE.FoodMeals.IconUrl(meal) %>" alt="" width="48" height="48" />
            <h2><%: TESTOPENCLAUDE.FoodMeals.Name(meal) %></h2>
            <span class="ft-meal-kcal"><%: Kcal(MealKcal(meal)) %> <small>kcal</small></span>
            <% If Not IsCheat Then %><button type="button" class="ft-meal-add" data-ft-add="<%= meal %>" aria-label="Añadir alimento a <%: TESTOPENCLAUDE.FoodMeals.Name(meal) %>" title="Añadir alimento"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 5v14M5 12h14"></path></svg></button><% End If %>
        </header>
        <% Dim mealEntries = EntriesOf(meal) %>
        <% If mealEntries.Count > 0 Then %>
        <ul class="ft-entries">
            <% For Each entry In mealEntries %>
            <li class="ft-swipe" data-ft-swipe>
                <button type="button" class="ft-swipe-delete" data-ft-swipe-delete tabindex="-1" aria-hidden="true">Eliminar</button>
                <button type="button" class="ft-entry" data-ft-entry="<%= entry.FoodEntryId %>" data-name="<%: entry.Name %>"
                        data-grams="<%= Inv(entry.Grams) %>" data-meal="<%= entry.Meal %>" data-kcal="<%= Inv(entry.Kcal) %>"
                        data-protein="<%= Inv(entry.Protein) %>" data-carbs="<%= Inv(entry.Carbs) %>" data-fat="<%= Inv(entry.Fat) %>">
                    <span class="ft-entry-main">
                        <span class="ft-entry-name"><%: entry.Name %></span>
                        <span class="ft-entry-line">
                            <span class="ft-entry-sub"><%: EntryDetail(entry) %></span>
                            <span class="ft-entry-macros"><i class="is-p">P <%: Macro(entry.Protein) %></i><i class="is-c">H <%: Macro(entry.Carbs) %></i><i class="is-f">G <%: Macro(entry.Fat) %></i></span>
                        </span>
                    </span>
                    <span class="ft-entry-kcal"><%: Kcal(entry.Kcal) %></span>
                </button>
            </li>
            <% Next %>
        </ul>
        <% End If %>
        <% If Not IsCheat AndAlso mealEntries.Count = 0 AndAlso CanCopyPrevious(meal) Then %>
        <div class="ft-meal-actions">
            <button type="button" class="ft-btn ft-btn-link" data-ft-copy="<%= meal %>" data-from="<%: PreviousDayKey %>">Repetir lo del día anterior</button>
        </div>
        <% End If %>
    </section>
    <% Next %>

    <% If Not IsCheat Then %>
    <%-- Herramientas del día (Scripts/food-tools.js): ideas para una comida (0.112) y copiar un día entero aquí (0.111). --%>
    <div class="ft-day-tools">
        <button type="button" class="ft-btn ft-btn-soft" data-ft-ideas-open><span aria-hidden="true">💡</span> <%: IdeaQuestion(DefaultMeal) %></button>
        <button type="button" class="ft-btn ft-btn-soft" data-ft-copyday-open><span aria-hidden="true">📋</span> Copiar un día entero aquí</button>
    </div>
    <% End If %>

    <section class="ft-card ft-exercise" aria-label="Ejercicio">
        <header class="ft-meal-head">
            <span class="ft-meal-emoji" aria-hidden="true">⚡</span>
            <h2>Ejercicio</h2>
            <span class="ft-meal-kcal is-plus"><%: If(ExerciseKcal > 0, "+", "") %><%: Kcal(ExerciseKcal) %> <small>kcal</small></span>
        </header>
        <% If Exercise.Count = 0 Then %>
        <p class="ft-empty">Sin ejercicio este día. Los entrenamientos y el surf que apuntes en BST Training se suman aquí solos.</p>
        <% Else %>
        <ul class="ft-entries">
            <% For Each item In Exercise %>
            <li class="ft-entry is-static">
                <span class="ft-sprite ft-exercise-cat" aria-hidden="true" style="background-image: url('<%: ExerciseAnimUrl(item) %>')"></span>
                <span class="ft-entry-main">
                    <span class="ft-entry-name"><%: item.Title %></span>
                    <span class="ft-entry-sub"><%: item.Minutes %> min · <%: If(item.Kind = "surf", "Surf", "BST Training") %></span>
                </span>
                <span class="ft-entry-kcal is-plus"><%: Kcal(item.Calories) %></span>
            </li>
            <% Next %>
        </ul>
        <% End If %>
    </section>
    </div>
</div>

<%-- Añadir alimento: buscar, recientes, escanear el código de barras o crear uno propio; luego la cantidad. --%>
<dialog class="ft-sheet ft-sheet-full" data-ft-add-dialog aria-labelledby="ftAddTitle">
    <div class="ft-sheet-inner">
        <div class="ft-sheet-head">
            <button type="button" class="ft-round-btn ft-sheet-back" data-ft-back hidden aria-label="Volver"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M14.5 5.5 8 12l6.5 6.5"></path></svg></button>
            <h2 id="ftAddTitle">Añadir a <span data-ft-meal-label>Desayuno</span></h2>
            <button type="button" class="ft-round-btn" data-ft-close aria-label="Cerrar"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"></path></svg></button>
        </div>
        <div class="ft-segment" role="group" aria-label="Comida">
            <% For Each meal In TESTOPENCLAUDE.FoodMeals.All %>
            <button type="button" class="ft-segment-btn" data-ft-meal-choice="<%= meal %>" aria-pressed="false"><%: TESTOPENCLAUDE.FoodMeals.Name(meal) %></button>
            <% Next %>
        </div>

        <div class="ft-tabs" role="tablist" aria-label="Cómo añadirlo" data-ft-tabs>
            <button type="button" class="ft-tab-btn is-active" role="tab" aria-selected="true" id="ftTab-search" aria-controls="ftPanel-search" data-ft-tab="search">Buscar</button>
            <button type="button" class="ft-tab-btn" role="tab" aria-selected="false" tabindex="-1" id="ftTab-recent" aria-controls="ftPanel-recent" data-ft-tab="recent">Recientes</button>
            <button type="button" class="ft-tab-btn" role="tab" aria-selected="false" tabindex="-1" id="ftTab-scan" aria-controls="ftPanel-scan" data-ft-tab="scan">Escanear</button>
            <button type="button" class="ft-tab-btn" role="tab" aria-selected="false" tabindex="-1" id="ftTab-create" aria-controls="ftPanel-create" data-ft-tab="create">Crear</button>
        </div>

        <div class="ft-panel" data-ft-panel="search" role="tabpanel" id="ftPanel-search" aria-labelledby="ftTab-search">
            <label class="ft-search">
                <svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="11" cy="11" r="6.5"></circle><path d="m16 16 4.5 4.5"></path></svg>
                <input type="search" data-ft-search placeholder="Plátano, yogur griego, Cola Cao…" autocomplete="off" enterkeyhint="search" aria-label="Buscar alimento" maxlength="80" />
            </label>
            <span class="ft-sprite ft-search-cat" data-ft-search-cat aria-hidden="true" hidden style="background-image: url('<%: AnimUrl("search") %>')"></span>
            <p class="ft-status" data-ft-search-status role="status">Escribe al menos 2 letras. Busca en alimentos básicos y en miles de productos del súper.</p>
            <%-- Lo que sueles tomar en esta comida (0.109): sale con el buscador vacío; «+» lo apunta con los gramos de la última vez. --%>
            <div class="ft-usual" data-ft-usual-box hidden>
                <h3 class="ft-usual-title">Sueles tomar en <span data-ft-usual-meal>desayuno</span></h3>
                <ul class="ft-results" data-ft-usual></ul>
            </div>
            <ul class="ft-results" data-ft-results></ul>
        </div>

        <div class="ft-panel" data-ft-panel="recent" role="tabpanel" id="ftPanel-recent" aria-labelledby="ftTab-recent" hidden>
            <p class="ft-status" data-ft-recent-status>Cargando…</p>
            <ul class="ft-results" data-ft-recent></ul>
        </div>

        <div class="ft-panel" data-ft-panel="scan" role="tabpanel" id="ftPanel-scan" aria-labelledby="ftTab-scan" hidden>
            <div class="ft-scan" data-ft-scan-box>
                <video data-ft-video playsinline muted></video>
                <div class="ft-scan-frame" aria-hidden="true"><span></span></div>
                <span class="ft-sprite ft-scan-cat" aria-hidden="true" style="background-image: url('<%: AnimUrl("scan") %>')"></span>
            </div>
            <p class="ft-status" data-ft-scan-status>Apunta la cámara al código de barras del envase.</p>
            <div class="ft-inline-form">
                <input type="text" inputmode="numeric" pattern="[0-9]*" maxlength="14" data-ft-code placeholder="O escribe el código" aria-label="Código de barras" />
                <button type="button" class="ft-btn ft-btn-primary" data-ft-code-go>Buscar</button>
            </div>
        </div>

        <div class="ft-panel" data-ft-panel="create" role="tabpanel" id="ftPanel-create" aria-labelledby="ftTab-create" hidden>
            <p class="ft-status" data-ft-create-intro>Copia los datos <strong>por 100 g</strong> de la etiqueta. Solo lo verás tú.</p>
            <p class="ft-status ft-edit-note" data-ft-edit-note hidden></p>
            <div class="ft-form-grid">
                <label class="ft-field ft-span-2"><span>Nombre</span><input type="text" data-ft-new="name" maxlength="150" /></label>
                <label class="ft-field"><span>Marca <em>(opcional)</em></span><input type="text" data-ft-new="brand" maxlength="100" /></label>
                <label class="ft-field"><span>Código de barras <em>(opcional)</em></span><input type="text" inputmode="numeric" data-ft-new="barcode" maxlength="14" /></label>
                <label class="ft-field"><span>Calorías (kcal)</span><input type="number" inputmode="decimal" min="0" max="900" step="0.1" data-ft-new="kcal" /></label>
                <label class="ft-field"><span>Proteínas (g)</span><input type="number" inputmode="decimal" min="0" max="100" step="0.1" data-ft-new="protein" /></label>
                <label class="ft-field"><span>Hidratos (g)</span><input type="number" inputmode="decimal" min="0" max="100" step="0.1" data-ft-new="carbs" /></label>
                <label class="ft-field"><span>Grasas (g)</span><input type="number" inputmode="decimal" min="0" max="100" step="0.1" data-ft-new="fat" /></label>
                <label class="ft-field"><span>Fibra (g) <em>(opcional)</em></span><input type="number" inputmode="decimal" min="0" max="100" step="0.1" data-ft-new="fiber" /></label>
                <label class="ft-field"><span>Azúcares (g) <em>(opcional)</em></span><input type="number" inputmode="decimal" min="0" max="100" step="0.1" data-ft-new="sugar" /></label>
                <label class="ft-field"><span>Sal (g) <em>(opcional)</em></span><input type="number" inputmode="decimal" min="0" max="100" step="0.01" data-ft-new="salt" /></label>
                <label class="ft-field ft-span-2"><span>Gramos de una ración o unidad <em>(opcional)</em></span><input type="number" inputmode="decimal" min="1" max="2000" step="1" data-ft-new="serving" /></label>
            </div>
            <p class="ft-error" data-ft-create-error role="alert"></p>
            <button type="button" class="ft-btn ft-btn-primary ft-btn-block" data-ft-create>Crear y elegir cantidad</button>
            <%-- 0.124: editar o eliminar un alimento propio (Scripts/food-diary.js). --%>
            <div class="ft-own-edit-actions" data-ft-own-actions hidden>
                <button type="button" class="ft-btn ft-btn-danger ft-btn-sm" data-ft-own-delete>Eliminar alimento</button>
                <button type="button" class="ft-btn ft-btn-link" data-ft-own-cancel>Cancelar</button>
            </div>
            <h3 class="ft-own-title" data-ft-own-title hidden>Tus alimentos</h3>
            <ul class="ft-results ft-own-list" data-ft-own-list></ul>
        </div>

        <div class="ft-panel ft-amount" data-ft-panel="amount" hidden>
            <div class="ft-amount-head">
                <span class="ft-avatar" data-ft-amount-avatar aria-hidden="true"></span>
                <div>
                    <h3 data-ft-amount-name></h3>
                    <p data-ft-amount-brand></p>
                </div>
            </div>
            <div class="ft-amount-kcal"><strong data-ft-amount-kcal>0</strong><span>kcal</span></div>
            <div class="ft-amount-macros">
                <div class="is-p"><strong data-ft-amount-protein>0</strong><span>Proteínas</span></div>
                <div class="is-c"><strong data-ft-amount-carbs>0</strong><span>Hidratos</span></div>
                <div class="is-f"><strong data-ft-amount-fat>0</strong><span>Grasas</span></div>
            </div>
            <p class="ft-extras" data-ft-amount-extras hidden></p>
            <div class="ft-amount-row">
                <label class="ft-field"><span>Cantidad</span><input type="number" inputmode="decimal" min="0.1" step="any" data-ft-amount-qty /></label>
                <label class="ft-field"><span>Unidad</span><select data-ft-amount-unit></select></label>
            </div>
            <div class="ft-quick" data-ft-quick></div>
            <p class="ft-status ft-last" data-ft-amount-last hidden></p>
            <p class="ft-status" data-ft-amount-per100></p>
            <p class="ft-error" data-ft-amount-error role="alert"></p>
            <button type="button" class="ft-btn ft-btn-primary ft-btn-block" data-ft-amount-save>Añadir</button>
            <button type="button" class="ft-btn ft-btn-link ft-btn-block" data-ft-amount-edit hidden>Editar este alimento</button>
        </div>
    </div>
</dialog>

<%-- Editar lo apuntado: cantidad, comida o quitarlo. --%>
<dialog class="ft-sheet ft-sheet-small" data-ft-edit-dialog aria-labelledby="ftEditTitle">
    <div class="ft-sheet-inner">
        <div class="ft-sheet-head">
            <h2 id="ftEditTitle" data-ft-edit-name>Editar</h2>
            <button type="button" class="ft-round-btn" data-ft-close aria-label="Cerrar"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"></path></svg></button>
        </div>
        <div class="ft-amount-kcal"><strong data-ft-edit-kcal>0</strong><span>kcal</span></div>
        <div class="ft-amount-row">
            <label class="ft-field"><span>Gramos</span><input type="number" inputmode="decimal" min="1" max="5000" step="any" data-ft-edit-grams /></label>
            <label class="ft-field"><span>Comida</span>
                <select data-ft-edit-meal>
                    <% For Each meal In TESTOPENCLAUDE.FoodMeals.All %><option value="<%= meal %>"><%: TESTOPENCLAUDE.FoodMeals.Name(meal) %></option><% Next %>
                </select>
            </label>
        </div>
        <p class="ft-error" data-ft-edit-error role="alert"></p>
        <div class="ft-sheet-actions">
            <button type="button" class="ft-btn ft-btn-danger" data-ft-edit-delete>Quitar</button>
            <button type="button" class="ft-btn ft-btn-primary" data-ft-edit-save>Guardar</button>
        </div>
    </div>
</dialog>

<%-- «¿Qué ceno?» (0.112, Scripts/food-tools.js): ideas con lo que ya sueles comer. --%>
<dialog class="ft-sheet ft-sheet-small ft-ideas-sheet" data-ft-ideas-dialog aria-labelledby="ftIdeasTitle">
    <div class="ft-sheet-inner">
        <div class="ft-sheet-head">
            <h2 id="ftIdeasTitle" data-ft-ideas-title><%: IdeaQuestion(DefaultMeal) %></h2>
            <button type="button" class="ft-round-btn" data-ft-close aria-label="Cerrar"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"></path></svg></button>
        </div>
        <div class="ft-segment" role="group" aria-label="Comida">
            <% For Each meal In TESTOPENCLAUDE.FoodMeals.All %>
            <button type="button" class="ft-segment-btn" data-ft-ideas-meal="<%= meal %>" data-question="<%: IdeaQuestion(meal) %>" aria-pressed="<%= If(meal = DefaultMeal, "true", "false") %>"><%: TESTOPENCLAUDE.FoodMeals.Name(meal) %></button>
            <% Next %>
        </div>
        <p class="ft-status" data-ft-ideas-status>Pensando…</p>
        <ul class="ft-ideas" data-ft-ideas-list></ul>
        <p class="ft-hint">Ideas con lo que ya has comido otras veces, con las cantidades ajustadas a lo que te queda.</p>
    </div>
</dialog>

<%-- Copiar un día entero (0.111, Scripts/food-tools.js). --%>
<dialog class="ft-sheet ft-sheet-small" data-ft-copyday-dialog aria-labelledby="ftCopyDayTitle">
    <div class="ft-sheet-inner">
        <div class="ft-sheet-head">
            <h2 id="ftCopyDayTitle">Copiar un día entero</h2>
            <button type="button" class="ft-round-btn" data-ft-close aria-label="Cerrar"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"></path></svg></button>
        </div>
        <p class="ft-status">Todo lo apuntado ese día (desayuno, comida, cena y aperitivos) se añade a <strong><%: If(IsToday, "hoy", DayTitle.ToLowerInvariant() & ", " & DaySubtitle) %></strong>. Lo que ya tengas aquí se queda.</p>
        <label class="ft-field"><span>Copiar desde</span><input type="date" data-ft-copyday-from value="<%: CopySourceKey %>" min="<%: MinDateKey %>" max="<%: MaxDateKey %>" /></label>
        <p class="ft-status ft-copyday-preview" data-ft-copyday-preview></p>
        <p class="ft-error" data-ft-copyday-error role="alert"></p>
        <div class="ft-sheet-actions">
            <button type="button" class="ft-btn ft-btn-link" data-ft-close>Cancelar</button>
            <button type="button" class="ft-btn ft-btn-primary" data-ft-copyday-go>Copiar</button>
        </div>
    </div>
</dialog>

<%-- Confirmar el cheat day (Scripts/food-cheat.js); al confirmar, la animación del gato y se recarga. --%>
<dialog class="ft-sheet ft-sheet-small ft-cheat-sheet" data-ft-cheat-dialog data-party="<%: AnimUrl("sushi") %>" aria-labelledby="ftCheatTitle">
    <div class="ft-sheet-inner">
        <div class="ft-sheet-head">
            <h2 id="ftCheatTitle">¿Cheat day?</h2>
            <button type="button" class="ft-round-btn" data-ft-close aria-label="Cerrar"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"></path></svg></button>
        </div>
        <img class="ft-cheat-preview" src="<%: CheatCatUrl %>" alt="" width="150" height="150" />
        <p class="ft-cheat-explain"><strong><%: If(IsToday, "Hoy", DayTitle & ", " & DaySubtitle) %></strong> contará como <strong><%: Kcal(TESTOPENCLAUDE.FoodService.CheatDayKcal) %> kcal</strong>, sin macros y sin poder añadir comidas. El ejercicio de BST Training sí se resta. Lo puedes quitar cuando quieras.</p>
        <p class="ft-error" data-ft-cheat-error role="alert"></p>
        <div class="ft-sheet-actions">
            <button type="button" class="ft-btn ft-btn-link" data-ft-close>Cancelar</button>
            <button type="button" class="ft-btn ft-btn-primary" data-ft-cheat-confirm>Confirmar cheat day</button>
        </div>
    </div>
</dialog>
</asp:Content>

<asp:Content ID="ScriptsContent" ContentPlaceHolderID="PageScripts" runat="server">
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/food-icons.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/food-diary.js") %>" data-zxing="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/zxing/index.min.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/food-cheat.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/food-tools.js") %>"></script>
</asp:Content>
