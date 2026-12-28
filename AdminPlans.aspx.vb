Imports System.Web.Script.Services
Imports System.Web.Services

''' <summary>
''' Planes por defecto (0.176): los tipos de sesión con los que se crea la semana y (0.177) los entrenamientos de
''' prueba del modo invitado. Son comunes a todos; lo guarda PlanTemplateService y «Restaurar» vuelve al de fábrica.
''' La lista y el editor los pinta Scripts/admin-plans.js.
''' </summary>
Public Class AdminPlans
    Inherits AdminPage

    Private Const NotAllowed As String = "No tienes permiso para hacer esto."

    ''' <summary>True si quien llama es un administrador activo (las PageMethods no pasan por AdminPage).</summary>
    Private Shared Function IsAdminRequest() As Boolean
        Dim user = UserService.GetById(CurrentUser.RequireId())
        Return user IsNot Nothing AndAlso user.IsAdmin AndAlso Not user.IsDisabled
    End Function

    Private Shared Function IsGuestKey(key As String) As Boolean
        Return key.StartsWith(PlanTemplateService.GuestPrefix, StringComparison.Ordinal)
    End Function

    ''' <summary>Plantilla de fábrica de una clave, o Nothing si la clave no existe.</summary>
    Private Shared Function DefaultFor(key As String) As PlanTemplate
        If String.IsNullOrEmpty(key) Then Return Nothing
        If IsGuestKey(key) Then Return GuestWorkouts.DefaultTemplate(key.Substring(PlanTemplateService.GuestPrefix.Length))
        Dim session = WorkoutGenerator.SessionKeys.FirstOrDefault(Function(k) PlanTemplateService.SessionPrefix & k = key)
        Return If(session Is Nothing, Nothing, WorkoutGenerator.DefaultSessionTemplate(session))
    End Function

    ''' <summary>Todos los planes: { ok, items: [{ key, kind, group, title, focus, blocks, edited }] }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function GetPlans() As Object
        If Not IsAdminRequest() Then Return New With {.ok = False, .message = NotAllowed}
        Dim keys = WorkoutGenerator.SessionKeys.Select(Function(k) New KeyValuePair(Of String, String)(PlanTemplateService.SessionPrefix & k, If(k.StartsWith("boxing"), "Boxeo", "Fuerza y acondicionamiento"))).
            Concat(GuestWorkouts.WorkoutKeys().Select(Function(p) New KeyValuePair(Of String, String)(PlanTemplateService.GuestPrefix & p.Key, p.Value)))
        Return New With {
            .ok = True,
            .items = keys.Select(Function(p)
                                     Dim changed = PlanTemplateService.Find(p.Key)
                                     Dim template = If(changed, DefaultFor(p.Key))
                                     Return New With {
                                         .key = p.Key,
                                         .kind = If(IsGuestKey(p.Key), "guest", "session"),
                                         .group = p.Value,
                                         .title = template.Title,
                                         .focus = template.Focus,
                                         .blocks = String.Join(", ", template.Blocks.Select(Function(b) b.Title)),
                                         .edited = changed IsNot Nothing
                                     }
                                 End Function).ToList()
        }
    End Function

    ''' <summary>Un plan para editarlo. Los ejercicios que ya no están en el catálogo no salen.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function GetPlan(key As String) As Object
        If Not IsAdminRequest() Then Return New With {.ok = False, .message = NotAllowed}
        Dim original = DefaultFor(key)
        If original Is Nothing Then Return New With {.ok = False, .message = "Ese plan no existe."}
        Dim changed = PlanTemplateService.Find(key)
        Dim template = If(changed, original)
        Dim isGuest = IsGuestKey(key)
        Dim names = If(isGuest, Nothing, ActiveExercises().ToDictionary(Function(x) x.ExerciseId))
        Return New With {
            .ok = True,
            .key = key,
            .title = template.Title,
            .focus = template.Focus,
            .level = template.Level,
            .edited = changed IsNot Nothing,
            .blocks = template.Blocks.Select(Function(b) New With {
                .title = b.Title, .type = b.Type, .zone = b.Zone, .auto = b.Auto, .sets = b.Sets,
                .exercises = b.Exercises.Where(Function(e) isGuest OrElse names.ContainsKey(e.ExerciseId)).Select(Function(e) New With {
                    .id = e.ExerciseId,
                    .name = If(isGuest, e.Name, If(names Is Nothing, "", names(e.ExerciseId).Name)),
                    .category = e.Category, .timed = (e.Metric = "time"), .sets = e.Sets, .amount = e.Amount, .rest = e.Rest
                }).ToList()
            }).ToList()
        }
    End Function

    ''' <summary>Ejercicios que se pueden poner: { ok, items: [{ id, name, category, type, equipment, timed, sets, amount, rest }] }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function GetExercises(guest As Boolean) As Object
        If Not IsAdminRequest() Then Return New With {.ok = False, .message = NotAllowed}
        Dim items = ActiveExercises().Select(Function(x) New With {
            .id = x.ExerciseId, .name = x.Name, .category = x.Category, .type = x.TypeLabel, .equipment = x.EquipmentText,
            .timed = (x.MetricType = "time"), .sets = x.DefaultSets,
            .amount = If(x.MetricType = "time", x.DefaultSeconds, x.DefaultReps).GetValueOrDefault(), .rest = WorkoutGenerator.ClampRest(x.DefaultRestSeconds)
        }).ToList()
        If guest Then
            items.AddRange(GuestWorkouts.OwnExercises().Where(Function(e) Not items.Any(Function(i) i.name = e.Name)).Select(Function(e) New With {
                .id = 0, .name = e.Name, .category = e.Category, .type = "Surf y movilidad", .equipment = "Peso corporal",
                .timed = (e.Metric = "time"), .sets = e.Sets, .amount = e.Amount, .rest = e.Rest
            }).ToList())
        End If
        Return New With {.ok = True, .items = items.OrderBy(Function(i) i.name, StringComparer.CurrentCultureIgnoreCase).ToList()}
    End Function

    ''' <summary>Guarda un plan. content = PlanTemplate en JSON; de los ejercicios solo se usan el id (o nombre y tipo) y sus cantidades.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SavePlan(key As String, content As String) As Object
        If Not IsAdminRequest() Then Return New With {.ok = False, .message = NotAllowed}
        If DefaultFor(key) Is Nothing Then Return New With {.ok = False, .message = "Ese plan no existe."}
        Dim isGuest = IsGuestKey(key)
        Try
            Dim catalog = ActiveExercises().ToDictionary(Function(x) x.ExerciseId)
            Dim current = PlanTemplateService.Find(key)
            Dim template = PlanTemplateService.Clean(Newtonsoft.Json.JsonConvert.DeserializeObject(Of PlanTemplate)(content), isGuest,
                Function(e)
                    Dim source As ExerciseCatalogItem = Nothing
                    If e.ExerciseId > 0 AndAlso catalog.TryGetValue(e.ExerciseId, source) Then
                        Return If(isGuest, CopyOf(source), New PlanTemplateExercise With {.ExerciseId = source.ExerciseId})
                    End If
                    Return If(isGuest, KnownExercise(e, current), Nothing)
                End Function)
            If isGuest Then
                ' Material del entrenamiento: el de sus ejercicios.
                Dim gear = template.Blocks.SelectMany(Function(b) b.Exercises).SelectMany(Function(e) EquipmentInfo.SplitNames(e.Equipment)).Distinct().ToList()
                template.Equipment = If(gear.Count = 0, "Peso corporal", String.Join(" · ", gear))
                GuestWorkouts.Check(key.Substring(PlanTemplateService.GuestPrefix.Length), template)
            End If
            PlanTemplateService.Save(key, template, CurrentUser.RequireId())
            Return New With {.ok = True, .message = "«" & template.Title & "» guardado."}
        Catch ex As ArgumentException
            Return New With {.ok = False, .message = ex.Message}
        Catch ex As Newtonsoft.Json.JsonException
            Return New With {.ok = False, .message = "Revisa los números: deben ser enteros."}
        End Try
    End Function

    ''' <summary>Vuelve al plan de fábrica.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function ResetPlan(key As String) As Object
        If Not IsAdminRequest() Then Return New With {.ok = False, .message = NotAllowed}
        Dim original = DefaultFor(key)
        If original Is Nothing Then Return New With {.ok = False, .message = "Ese plan no existe."}
        PlanTemplateService.Reset(key)
        Return New With {.ok = True, .message = "«" & original.Title & "» vuelve a ser el original."}
    End Function

    Private Shared Function ActiveExercises() As List(Of ExerciseCatalogItem)
        Return CatalogService.Search("", "", "active")
    End Function

    Private Shared Function CopyOf(source As ExerciseCatalogItem) As PlanTemplateExercise
        Return New PlanTemplateExercise With {
            .ExerciseId = source.ExerciseId, .Name = source.Name, .Category = source.Category, .Metric = source.MetricType,
            .Instructions = source.Instructions, .Equipment = If(source.EquipmentMask = 0, "", source.EquipmentText)
        }
    End Function

    ''' <summary>Uno propio del modo invitado o que ya estaba en este entrenamiento (aunque se haya quitado del catálogo).</summary>
    Private Shared Function KnownExercise(e As PlanTemplateExercise, current As PlanTemplate) As PlanTemplateExercise
        Dim saved = If(current Is Nothing, Nothing, current.Blocks.SelectMany(Function(b) b.Exercises).
            FirstOrDefault(Function(x) x.Name = e.Name AndAlso x.Category = e.Category))
        If saved Is Nothing Then Return GuestWorkouts.OwnExercise(e.Name, e.Category)
        Return New PlanTemplateExercise With {
            .ExerciseId = saved.ExerciseId, .Name = saved.Name, .Category = saved.Category, .Metric = saved.Metric,
            .Instructions = saved.Instructions, .Equipment = saved.Equipment
        }
    End Function

End Class
