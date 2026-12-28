<%@ Control Language="VB" %>
<%-- Menú de administración (0.158), igual en todas las páginas Admin*. En escritorio, pestañas; en el móvil, un botón
     con la sección actual que abre una ventana con todas (app.js). Una sección nueva se añade en Sections y en Groups. --%>
<script runat="server">
    ' Página, nombre e icono, en el orden de las pestañas. MA'S FOOD TRACKER va aparte porque lleva su imagen.
    Private Shared ReadOnly Sections As String()() = {
        New String() {"AdminUsers", "Usuarios", "<circle cx=""9"" cy=""8.5"" r=""3.2""></circle><path d=""M3.5 19.5c.6-3.2 2.8-5 5.5-5s4.9 1.8 5.5 5""></path><circle cx=""17"" cy=""9.5"" r=""2.4""></circle><path d=""M16 14.6c2.3.1 3.9 1.6 4.5 4.4""></path>"},
        New String() {"AdminExercises", "Ejercicios", "<path d=""M4 9v6M7 6.5v11M17 6.5v11M20 9v6M7 12h10""></path>"},
        New String() {"AdminEquipment", "Material", "<path d=""M12 3 4 7v10l8 4 8-4V7z""></path><path d=""m4 7 8 4 8-4M12 11v10""></path>"},
        New String() {"AdminClubWorkouts", "Entrenos del club", "<rect x=""5"" y=""4.5"" width=""14"" height=""16"" rx=""2.5""></rect><path d=""M9 3h6v3H9zM8.5 11h7M8.5 15h5""></path>"},
        New String() {"AdminPlans", "Planes", "<rect x=""3.5"" y=""4"" width=""17"" height=""16"" rx=""2.5""></rect><path d=""M7.5 9h2M12.5 9h4M7.5 13h2M12.5 13h4M7.5 17h2M12.5 17h4""></path>"},
        New String() {"AdminFavorites", "Favoritos", "<path d=""m12 3.5 2.6 5.4 5.9.8-4.3 4.1 1 5.9-5.2-2.9-5.2 2.9 1-5.9L3.5 9.7l5.9-.8z""></path>"},
        New String() {"AdminChallenges", "Retos", "<path d=""M8 4h8v5a4 4 0 0 1-8 0zM8 5.5H4.5V7A3.5 3.5 0 0 0 8 10.5M16 5.5h3.5V7a3.5 3.5 0 0 1-3.5 3.5M12 13v4M8.5 20h7M10 20c0-2 .5-3 2-3s2 1 2 3""></path>"},
        New String() {"AdminAnnouncements", "Avisos", "<path d=""M4 10v4h3l8 4.5v-13L7 10zM18 9.5a3.5 3.5 0 0 1 0 5M7.5 14l1 5h2.5l-1-3.7""></path>"},
        New String() {"AdminEvents", "Eventos", "<rect x=""3.5"" y=""5"" width=""17"" height=""15"" rx=""2.5""></rect><path d=""M3.5 9.5h17M8 3v4M16 3v4M9.5 14.5l2 2 3.5-3.5""></path>"},
        New String() {"AdminErrors", "Errores", "<path d=""M12 4 2.8 19.5h18.4zM12 10v4.5M12 17v.01""></path>"},
        New String() {"AdminApi", "API", "<path d=""m8 8-4.5 4L8 16M16 8l4.5 4-4.5 4M13.5 5l-3 14""></path>"},
        New String() {"Stats", "Estadísticas", "<path d=""M4 20h16M7 16v-5M12 16V5M17 16V9""></path>"}
    }

    ' Grupos de la ventana del móvil: título y páginas («Food» = MA'S FOOD TRACKER).
    Private Shared ReadOnly Groups As String()() = {
        New String() {"Entrenamiento", "AdminExercises", "AdminEquipment", "AdminPlans", "AdminClubWorkouts", "AdminFavorites"},
        New String() {"Club", "AdminUsers", "AdminChallenges", "AdminAnnouncements", "AdminEvents", "Stats"},
        New String() {"Sistema", "AdminErrors", "AdminApi", "Food"}
    }

    Private Function Find(key As String) As String()
        Return Array.Find(Sections, Function(s) s(0) = key)
    End Function

    Private Function CurrentKey() As String
        Return System.IO.Path.GetFileNameWithoutExtension(Request.AppRelativeCurrentExecutionFilePath)
    End Function

    Private Function IsCurrent(key As String) As Boolean
        Return String.Equals(key, CurrentKey(), StringComparison.OrdinalIgnoreCase)
    End Function

    Private Function Svg(path As String) As String
        Return "<svg viewBox=""0 0 24 24"" aria-hidden=""true"">" & path & "</svg>"
    End Function
</script>
<nav class="admin-tabs" aria-label="Secciones de administración">
    <% For Each section In Sections %>
    <% If section(0) = "Stats" Then %>
    <a class="admin-tab admin-tab-food" href="<%: ResolveUrl("~/Food/Default.aspx") %>"><img src="<%: ResolveUrl("~/Content/Images/icon-food-64.png") %>" alt="" width="18" height="18" /> MA'S FOOD TRACKER</a>
    <% End If %>
    <a class="admin-tab<%= If(IsCurrent(section(0)), " is-active", "") %>" href="<%: ResolveUrl("~/" & section(0) & ".aspx") %>"<%= If(IsCurrent(section(0)), " aria-current=""page""", "") %>><%: section(1) %></a>
    <% Next %>
</nav>
<% Dim current = If(Array.Find(Sections, Function(s) IsCurrent(s(0))), Sections(0)) %>
<button type="button" class="admin-picker" data-admin-menu-open aria-haspopup="dialog" aria-label="Sección: <%: current(1) %>. Cambiar de sección">
    <span class="admin-picker-icon"><%= Svg(current(2)) %></span>
    <span class="admin-picker-name"><%: current(1) %></span>
    <svg class="admin-picker-arrow" viewBox="0 0 24 24" aria-hidden="true"><path d="m6 9 6 6 6-6"></path></svg>
</button>
<dialog class="tab-more-dialog admin-menu" data-admin-menu aria-labelledby="adminMenuTitle">
    <div class="tab-more-list">
        <h2 class="tab-more-title" id="adminMenuTitle">Administración</h2>
        <% For Each group In Groups %>
        <h3 class="admin-menu-group"><%: group(0) %></h3>
        <div class="admin-menu-grid">
            <% For i = 1 To group.Length - 1 %>
            <% If group(i) = "Food" Then %>
            <a class="admin-menu-item" href="<%: ResolveUrl("~/Food/Default.aspx") %>"><img src="<%: ResolveUrl("~/Content/Images/icon-food-64.png") %>" alt="" width="26" height="26" /><span>Food Tracker</span></a>
            <% Else %>
            <% Dim item = Find(group(i)) %>
            <a class="admin-menu-item<%= If(IsCurrent(item(0)), " is-active", "") %>" href="<%: ResolveUrl("~/" & item(0) & ".aspx") %>"<%= If(IsCurrent(item(0)), " aria-current=""page""", "") %>><%= Svg(item(2)) %><span><%: item(1) %></span></a>
            <% End If %>
            <% Next %>
        </div>
        <% Next %>
        <button type="button" class="btn btn-ghost">Cerrar</button>
    </div>
</dialog>
