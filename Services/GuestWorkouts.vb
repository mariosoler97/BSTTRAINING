Imports System.Collections.Specialized
Imports System.Globalization

''' <summary>Duración y número de personas elegidos en el modo invitado (van en la URL: min y p).</summary>
Public Class GuestOptions
    Public Shared ReadOnly DurationChoices As Integer() = {10, 20, 30, 45, 60}
    Public Const DefaultMinutes As Integer = 30

    ''' <summary>Duración objetivo en minutos (una de DurationChoices).</summary>
    Public Property Minutes As Integer = DefaultMinutes
    ''' <summary>1 = solo, 2 = en pareja, 3 = en grupo (3 o más).</summary>
    Public Property People As Integer = 1

    Public Shared Function FromQuery(query As NameValueCollection) As GuestOptions
        Dim result As New GuestOptions()
        Dim minutes As Integer
        If query IsNot Nothing AndAlso Integer.TryParse(query("min"), NumberStyles.Integer, CultureInfo.InvariantCulture, minutes) AndAlso
           DurationChoices.Contains(minutes) Then
            result.Minutes = minutes
        End If
        Dim people As Integer
        If query IsNot Nothing AndAlso Integer.TryParse(query("p"), NumberStyles.Integer, CultureInfo.InvariantCulture, people) Then
            result.People = Math.Min(3, Math.Max(1, people))
        End If
        Return result
    End Function

    Public ReadOnly Property QueryString As String
        Get
            Return "min=" & Minutes.ToString(CultureInfo.InvariantCulture) & "&p=" & People.ToString(CultureInfo.InvariantCulture)
        End Get
    End Property

    Public ReadOnly Property PeopleLabel As String
        Get
            Return LabelFor(People)
        End Get
    End Property

    Public Shared Function LabelFor(people As Integer) As String
        Select Case people
            Case 2
                Return "En pareja"
            Case 3
                Return "En grupo"
            Case Else
                Return "Solo"
        End Select
    End Function
End Class

''' <summary>Grupo de entrenamientos del modo invitado (cuerpo completo, piernas, core…).</summary>
Public Class GuestGroup
    Public Property Key As String
    Public Property Title As String
    Public Property Description As String
    ''' <summary>Contenido SVG (trazos) del icono.</summary>
    Public Property IconPaths As String
    Public Property PairFinisher As String()
    Public Property GroupFinisher As String()
    Public Property WorkoutTitles As New List(Of String)

    Public ReadOnly Property Icon As String
        Get
            Return "<svg viewBox=""0 0 24 24"" width=""26"" height=""26"" fill=""none"" stroke=""currentColor"" stroke-width=""1.8"" stroke-linecap=""round"" stroke-linejoin=""round"" aria-hidden=""true"">" & IconPaths & "</svg>"
        End Get
    End Property

    Public ReadOnly Property WorkoutCount As Integer
        Get
            Return WorkoutTitles.Count
        End Get
    End Property

    Public ReadOnly Property WorkoutSummary As String
        Get
            Return String.Join(" · ", WorkoutTitles)
        End Get
    End Property
End Class

''' <summary>Entrenamiento del modo invitado ya adaptado a la duración y a las personas (no se guarda en la base de datos).</summary>
Public Class GuestWorkout
    Public Property Key As String
    Public Property GroupKey As String
    Public Property Title As String
    Public Property Focus As String
    Public Property Level As String
    Public Property EquipmentText As String
    Public Property IncludesBoxing As Boolean
    Public Property Options As New GuestOptions()
    Public Property Blocks As New List(Of TrainingBlock)

    Public ReadOnly Property BlockCount As Integer
        Get
            Return Blocks.Count
        End Get
    End Property

    Public ReadOnly Property ExerciseCount As Integer
        Get
            Return Blocks.Sum(Function(b) b.Exercises.Count)
        End Get
    End Property

    Public ReadOnly Property TeamExerciseCount As Integer
        Get
            Return Blocks.Sum(Function(b) b.Exercises.Where(Function(x) GuestWorkouts.IsTeamExercise(x.Name)).Count())
        End Get
    End Property

    ''' <summary>Duración estimada en minutos (trabajo + descansos; ~3 s por repetición).</summary>
    Public ReadOnly Property EstimatedMinutes As Integer
        Get
            Dim seconds = 0
            For Each block In Blocks
                For Each exercise In block.Exercises
                    seconds += GuestWorkouts.ExerciseSeconds(Math.Max(1, exercise.Sets), exercise.IsTimed,
                                                             exercise.Reps.GetValueOrDefault(10), exercise.Seconds.GetValueOrDefault(30), exercise.RestSeconds)
                Next
            Next
            ' Descansos entre bloques (0.97).
            For i = 0 To Blocks.Count - 2
                seconds += WorkoutGenerator.ClampBlockRest(Blocks(i).RestAfterSeconds)
            Next
            Return Math.Max(5, CInt(Math.Round(seconds / 60.0)))
        End Get
    End Property

    Public ReadOnly Property PeopleLabel As String
        Get
            Return Options.PeopleLabel
        End Get
    End Property

    Public ReadOnly Property Url As String
        Get
            Return "~/Guest.aspx?w=" & Key & "&" & Options.QueryString
        End Get
    End Property

    Public ReadOnly Property BlockSummary As String
        Get
            Return String.Join(", ", Blocks.Select(Function(b) b.Title))
        End Get
    End Property
End Class

''' <summary>
''' Entrenamientos del modo invitado, organizados por grupos. Se construyen en memoria a partir del
''' catálogo inicial (SeedExercises) y de unos ejercicios propios del modo invitado (en pareja, en
''' grupo y de surf), sin depender de una cuenta; los que cambia un administrador (0.177) salen de la memoria de PlanTemplateService. Cada entrenamiento se adapta
''' a la duración elegida (series, ejercicios y bloques) y, si sois varios, cambia ejercicios por su
''' versión sincronizada y añade un bloque final en equipo.
''' </summary>
Public NotInheritable Class GuestWorkouts

    Private Shared ReadOnly _data As New Lazy(Of Definitions)(AddressOf BuildDefinitions)

    Public Shared Function Groups() As List(Of GuestGroup)
        Dim defs = Workouts()
        For Each grp In _data.Value.Groups
            grp.WorkoutTitles = defs.Where(Function(w) w.GroupKey = grp.Key).Select(Function(w) w.Title).ToList()
        Next
        Return _data.Value.Groups
    End Function

    ''' <summary>Los de fábrica, con los que ha cambiado un administrador en su sitio (0.177, PlanTemplateService).</summary>
    Private Shared Function Workouts() As List(Of WorkoutDef)
        Return _data.Value.Workouts.Select(
            Function(d)
                Dim changed = PlanTemplateService.Find(PlanTemplateService.GuestPrefix & d.Key)
                Return If(changed Is Nothing, d, FromTemplate(d, changed))
            End Function).ToList()
    End Function

    Private Shared Function FromTemplate(original As WorkoutDef, template As PlanTemplate) As WorkoutDef
        Return New WorkoutDef With {
            .Key = original.Key, .GroupKey = original.GroupKey, .Title = template.Title, .Focus = template.Focus,
            .Level = template.Level, .Equipment = template.Equipment,
            .Blocks = template.Blocks.Select(Function(b) New BlockRef With {
                .Title = b.Title, .BlockType = b.Type,
                .Exercises = b.Exercises.Select(Function(x) New ExerciseRef With {
                    .Name = x.Name, .Category = x.Category, .Sets = x.Sets, .Rest = WorkoutGenerator.ClampRest(x.Rest),
                    .Reps = If(x.Metric = "time", CType(Nothing, Integer?), x.Amount),
                    .Seconds = If(x.Metric = "time", x.Amount, CType(Nothing, Integer?)),
                    .Item = New ExerciseCatalogItem With {.Name = x.Name, .Category = x.Category, .MetricType = x.Metric, .Instructions = x.Instructions},
                    .EquipmentText = If(x.Equipment, "")
                }).ToArray()
            }).ToArray()
        }
    End Function

    ' ---- Para el editor (AdminPlans.aspx)

    ''' <summary>Claves de los entrenamientos con el nombre de su grupo, en el orden de la página de invitados.</summary>
    Public Shared Function WorkoutKeys() As List(Of KeyValuePair(Of String, String))
        Return _data.Value.Groups.SelectMany(Function(g) _data.Value.Workouts.Where(Function(w) w.GroupKey = g.Key).
            Select(Function(w) New KeyValuePair(Of String, String)(w.Key, g.Title))).ToList()
    End Function

    ''' <summary>Entrenamiento de fábrica como plantilla; Nothing si no existe.</summary>
    Public Shared Function DefaultTemplate(key As String) As PlanTemplate
        Dim def = _data.Value.Workouts.FirstOrDefault(Function(w) w.Key = key)
        If def Is Nothing Then Return Nothing
        Return New PlanTemplate With {
            .Title = def.Title, .Focus = def.Focus, .Level = def.Level, .Equipment = def.Equipment,
            .Blocks = def.Blocks.Select(Function(b) New PlanTemplateBlock With {
                .Title = b.Title, .Type = b.BlockType,
                .Exercises = b.Exercises.Select(
                    Function(x)
                        Dim item = OwnExercise(x.Name, x.Category)
                        item.Sets = x.Sets
                        item.Amount = If(item.Metric = "time", x.Seconds, x.Reps).GetValueOrDefault()
                        item.Rest = x.Rest
                        Return item
                    End Function).ToList()
            }).ToList()
        }
    End Function

    ''' <summary>Ejercicio propio del modo invitado o del catálogo inicial, con su copia completa; Nothing si no existe.</summary>
    Public Shared Function OwnExercise(name As String, category As String) As PlanTemplateExercise
        Dim source = Lookup(name, category)
        If source Is Nothing OrElse IsTeam(source) Then Return Nothing
        Return New PlanTemplateExercise With {
            .Name = source.Name, .Category = source.Category, .Metric = source.MetricType, .Instructions = source.Instructions,
            .Equipment = String.Join(" · ", EquipmentInfo.Defaults().Where(Function(e) (e.Mask And source.EquipmentMask) <> 0).Select(Function(e) e.Name)),
            .Sets = source.DefaultSets, .Rest = source.DefaultRestSeconds,
            .Amount = If(source.MetricType = "time", source.DefaultSeconds, source.DefaultReps).GetValueOrDefault()
        }
    End Function

    ''' <summary>Ejercicios de surf y movilidad, que no están en el catálogo.</summary>
    Public Shared Function OwnExercises() As List(Of PlanTemplateExercise)
        Return _extras.Value.Where(Function(x) Not IsTeam(x)).Select(Function(x) OwnExercise(x.Name, x.Category)).ToList()
    End Function

    ''' <summary>Prueba que un entrenamiento cambiado se puede construir con cualquier duración y número de personas.</summary>
    Public Shared Sub Check(key As String, template As PlanTemplate)
        Dim def = FromTemplate(_data.Value.Workouts.First(Function(w) w.Key = key), template)
        For Each minutes In GuestOptions.DurationChoices
            For Each people In {1, 2, 3}
                Materialize(def, New GuestOptions With {.Minutes = minutes, .People = people})
            Next
        Next
    End Sub

    Private Shared Function IsTeam(item As ExerciseCatalogItem) As Boolean
        Return item.Category = Pair OrElse item.Category = Team
    End Function

    Public Shared Function GetGroup(key As String) As GuestGroup
        If String.IsNullOrWhiteSpace(key) Then Return Nothing
        Return Groups().FirstOrDefault(Function(g) String.Equals(g.Key, key.Trim(), StringComparison.OrdinalIgnoreCase))
    End Function

    ''' <summary>Entrenamientos de un grupo, adaptados a las opciones.</summary>
    Public Shared Function ForGroup(groupKey As String, options As GuestOptions) As List(Of GuestWorkout)
        Return Workouts().
            Where(Function(d) String.Equals(d.GroupKey, groupKey, StringComparison.OrdinalIgnoreCase)).
            Select(Function(d) Materialize(d, options)).ToList()
    End Function

    Public Shared Function GetByKey(key As String, options As GuestOptions) As GuestWorkout
        If String.IsNullOrWhiteSpace(key) Then Return Nothing
        Dim def = Workouts().FirstOrDefault(Function(d) String.Equals(d.Key, key.Trim(), StringComparison.OrdinalIgnoreCase))
        If def Is Nothing Then Return Nothing
        Return Materialize(def, If(options, New GuestOptions()))
    End Function

    Public Shared Function IsTeamExercise(name As String) As Boolean
        Return TeamNames.Value.Contains(name)
    End Function

    ''' <summary>Segundos que ocupa un ejercicio (trabajo + descanso por serie; ~3 s por repetición).</summary>
    Public Shared Function ExerciseSeconds(sets As Integer, timed As Boolean, reps As Integer, seconds As Integer, rest As Integer) As Integer
        Dim work = If(timed, seconds, reps * 3)
        Return Math.Max(1, sets) * (work + Math.Max(0, rest))
    End Function

    ' =====================================================================================
    ' Ejercicios propios del modo invitado (no se insertan en la base de datos).
    ' =====================================================================================

    Private Const Pair As String = "Pareja"
    Private Const Team As String = "Grupo"

    Private Shared ReadOnly _extras As New Lazy(Of List(Of ExerciseCatalogItem))(AddressOf BuildExtras)

    Private Shared ReadOnly TeamNames As New Lazy(Of HashSet(Of String))(
        Function() New HashSet(Of String)(_extras.Value.Where(Function(x) x.Category = Pair OrElse x.Category = Team).Select(Function(x) x.Name)))

    Private Shared Function BuildExtras() As List(Of ExerciseCatalogItem)
        Dim items As New List(Of ExerciseCatalogItem)

        ' ---- Surf y movilidad (para cualquiera) ----
        items.Add(X("Pop-up en el suelo", "Fuerza", "reps", 8, Nothing,
            "Tumbado boca abajo como sobre la tabla, empuja con las manos y sube de un salto a la postura de surf: pies en línea y rodillas flexionadas. Vuelve abajo con control."))
        items.Add(X("Postura de surf isométrica", "Fuerza", "time", Nothing, 30,
            "Pies en línea, más separados que la cadera, rodillas flexionadas y brazos abiertos. Mirada al frente y peso centrado."))
        items.Add(X("Remada en superman", "Core", "time", Nothing, 40,
            "Boca abajo con el pecho y las piernas despegados del suelo, simula la remada alternando brazos largos."))
        items.Add(X("Estiramiento de flexores de cadera", "Movilidad", "time", Nothing, 40,
            "Rodilla atrás apoyada en el suelo y pie delantero adelantado. Lleva la cadera hacia delante sin arquear la lumbar. Cambia de lado a mitad."))
        items.Add(X("Apertura torácica en cuadrupedia", "Movilidad", "reps", 8, Nothing,
            "En cuadrupedia, mano detrás de la nuca: lleva el codo hacia el techo siguiéndolo con la mirada. Alterna los lados."))
        items.Add(X("Estiramiento de isquios", "Movilidad", "time", Nothing, 40,
            "Una pierna estirada delante con el talón apoyado. Inclina el tronco desde la cadera con la espalda larga. Cambia a mitad."))
        items.Add(X("Postura del niño con alcance lateral", "Movilidad", "time", Nothing, 40,
            "Sentado sobre los talones, estira los brazos al frente y llévalos a un lado y luego al otro. Respira hondo."))
        items.Add(X("Rotación torácica tumbado", "Movilidad", "reps", 8, Nothing,
            "Tumbado de lado con las rodillas dobladas, abre el brazo de arriba hasta el otro lado como un libro. Alterna los lados."))

        ' ---- En pareja: sincronizados ----
        items.Add(X("Sentadilla sincronizada con choque de manos", Pair, "reps", 12, Nothing,
            "Frente a frente. Bajad a la vez y, al subir, chocad las manos. Uno marca el ritmo en voz alta."))
        items.Add(X("Plancha frente a frente con choque de manos", Pair, "reps", 20, Nothing,
            "En plancha, cabeza con cabeza. A la vez, chocad mano derecha con derecha y luego izquierda con izquierda sin mover la cadera."))
        items.Add(X("Burpee sincronizado", Pair, "reps", 8, Nothing,
            "Uno al lado del otro: bajáis, subís y saltáis a la vez. Si uno se adelanta, espera al otro."))
        items.Add(X("Sentadilla isométrica espalda con espalda", Pair, "time", Nothing, 40,
            "Espalda contra espalda y brazos cruzados. Bajad juntos hasta que las rodillas formen 90° y aguantad apoyándoos el uno en el otro."))
        items.Add(X("Zancadas en espejo", Pair, "reps", 12, Nothing,
            "Frente a frente. A la vez, uno da la zancada hacia delante y el otro hacia atrás, como un espejo. Alternad piernas."))
        items.Add(X("Abdominales con choque de manos", Pair, "reps", 15, Nothing,
            "Sentados frente a frente con los pies enganchados. Bajad a la vez y, al subir, chocad las manos arriba."))
        items.Add(X("Mountain climbers en espejo", Pair, "time", Nothing, 30,
            "En plancha, cabeza con cabeza. Llevad las rodillas al pecho al mismo ritmo, como si fuerais un reflejo."))
        items.Add(X("Relevo: plancha y burpees", Pair, "time", Nothing, 40,
            "Uno aguanta la plancha mientras el otro hace burpees. A mitad de tiempo cambiáis los papeles."))
        items.Add(X("Sombra en espejo", Pair, "time", Nothing, 90,
            "Frente a frente y en guardia. Uno lanza combinaciones y el otro las copia como un espejo. Cambiad el que guía a mitad de ronda."))
        items.Add(X("Pop-up sincronizado", Pair, "reps", 8, Nothing,
            "Tumbados uno al lado del otro como en la tabla. A la señal de uno, subís a la vez a la postura de surf y volvéis abajo."))
        items.Add(X("Flexiones con choque de manos", Pair, "reps", 10, Nothing,
            "En plancha, cabeza con cabeza. Haced una flexión a la vez y al subir chocad una mano. Alternad la mano."))
        items.Add(X("Tirón isométrico de manos", Pair, "time", Nothing, 30,
            "De pie y frente a frente, agarraos de las muñecas y tirad hacia atrás a la vez con la espalda recta y los omóplatos juntos."))
        items.Add(X("Estiramiento asistido en pareja", Pair, "time", Nothing, 40,
            "Sentados frente a frente con las piernas abiertas y agarrados de las manos. Uno se inclina atrás despacio mientras el otro se estira hacia delante. Cambiad a mitad."))

        ' ---- En grupo (3 o más): sincronizados ----
        items.Add(X("Sentadillas en círculo sincronizadas", Team, "reps", 15, Nothing,
            "En círculo y mirando al centro. Uno cuenta en voz alta y todos bajáis y subís a la vez."))
        items.Add(X("Ola de burpees", Team, "reps", 6, Nothing,
            "En fila. Cada uno hace su burpee justo después del de al lado, como una ola que recorre la fila de un extremo a otro."))
        items.Add(X("Plancha en círculo con choque de manos", Team, "time", Nothing, 40,
            "En plancha formando un círculo con las cabezas hacia el centro. Chocad la mano con el compañero de un lado y luego con el del otro."))
        items.Add(X("Saltos de tijera al unísono", Team, "time", Nothing, 40,
            "Todos al mismo ritmo, contando en voz alta. Si alguien se descuadra, el grupo le espera."))
        items.Add(X("Relevo de mountain climbers", Team, "time", Nothing, 45,
            "Uno hace mountain climbers mientras el resto aguanta la plancha. Cambiad de persona cada 10-15 segundos."))
        items.Add(X("Sentadilla isométrica en círculo", Team, "time", Nothing, 40,
            "Hombro con hombro y los brazos por encima de los compañeros. Bajad a la vez a media sentadilla y aguantad juntos."))
        items.Add(X("Pop-up en grupo a la señal", Team, "reps", 8, Nothing,
            "Tumbados en fila como en el pico. Uno grita «¡ola!» y todos subís a la postura de surf a la vez. Turnaos para dar la señal."))
        items.Add(X("Sombra con líder", Team, "time", Nothing, 90,
            "En guardia mirando a un líder que lanza combinaciones; el grupo las copia. Cambiad de líder en cada ronda."))
        items.Add(X("Zancadas en cadena", Team, "reps", 12, Nothing,
            "En fila, con las manos en los hombros del de delante. Avanzad con zancadas a la vez, contando en voz alta."))
        items.Add(X("Abdominales en estrella", Team, "reps", 15, Nothing,
            "Tumbados en círculo con los pies hacia el centro. Subid a la vez y chocad las manos con los de al lado."))
        items.Add(X("Estiramiento en círculo", Team, "time", Nothing, 40,
            "De pie en círculo y agarrados de las manos. Inclinaos todos hacia atrás despacio, luego hacia un lado y hacia el otro."))

        Return items
    End Function

    Private Shared Function X(name As String, category As String, metric As String, reps As Integer?, seconds As Integer?, instructions As String) As ExerciseCatalogItem
        Return New ExerciseCatalogItem With {
            .Name = name, .Description = instructions, .Category = category, .FocusArea = category,
            .EquipmentMask = 0, .MetricType = metric, .DefaultSets = 2, .DefaultReps = reps, .DefaultSeconds = seconds,
            .DefaultRestSeconds = 30, .Difficulty = 2, .Instructions = instructions, .IsActive = True
        }
    End Function

    ''' <summary>Versión en pareja / en grupo de algunos ejercicios individuales (fuera del calentamiento).</summary>
    Private Shared ReadOnly TeamSwaps As New Dictionary(Of String, String())(StringComparer.Ordinal) From {
        {"Sentadilla al aire", {"Sentadilla sincronizada con choque de manos", "Sentadillas en círculo sincronizadas"}},
        {"Plancha frontal", {"Plancha frente a frente con choque de manos", "Plancha en círculo con choque de manos"}},
        {"Burpee", {"Burpee sincronizado", "Ola de burpees"}},
        {"Zancada alterna", {"Zancadas en espejo", "Zancadas en cadena"}},
        {"Sit-up", {"Abdominales con choque de manos", "Abdominales en estrella"}},
        {"Mountain climbers", {"Mountain climbers en espejo", "Relevo de mountain climbers"}},
        {"Flexiones", {"Flexiones con choque de manos", Nothing}},
        {"Sombra jab-cross", {"Sombra en espejo", "Sombra con líder"}},
        {"Salto de tijera", {Nothing, "Saltos de tijera al unísono"}},
        {"Pop-up en el suelo", {"Pop-up sincronizado", "Pop-up en grupo a la señal"}}
    }

    ' =====================================================================================
    ' Grupos y entrenamientos
    ' =====================================================================================

    Private NotInheritable Class Definitions
        Public Groups As New List(Of GuestGroup)
        Public Workouts As New List(Of WorkoutDef)
    End Class

    Private NotInheritable Class WorkoutDef
        Public Key As String
        Public GroupKey As String
        Public Title As String
        Public Focus As String
        Public Level As String
        Public Equipment As String
        Public Blocks As BlockRef()
    End Class

    Private NotInheritable Class ExerciseRef
        Public Name As String
        Public Category As String
        Public Sets As Integer
        Public Reps As Integer?
        Public Seconds As Integer?
        Public Rest As Integer
        ''' <summary>Copia del ejercicio en un entrenamiento cambiado (0.177) y su material; Nothing = se busca por nombre.</summary>
        Public Item As ExerciseCatalogItem
        Public EquipmentText As String

        Public Function Clone() As ExerciseRef
            Return DirectCast(MemberwiseClone(), ExerciseRef)
        End Function

        Public Function TotalSeconds(timed As Boolean) As Integer
            Return ExerciseSeconds(Sets, timed, Reps.GetValueOrDefault(10), Seconds.GetValueOrDefault(30), Rest)
        End Function
    End Class

    Private NotInheritable Class BlockRef
        Public Title As String
        Public BlockType As String
        Public Exercises As ExerciseRef()
    End Class

    ''' <summary>Bloque mientras se adapta (lista modificable).</summary>
    Private NotInheritable Class WorkBlock
        Public Title As String
        Public BlockType As String
        Public IsTeam As Boolean
        ''' <summary>Bloque que no se alarga (vuelta a la calma).</summary>
        Public IsFixed As Boolean
        Public Exercises As New List(Of ExerciseRef)

        Public ReadOnly Property IsWarmup As Boolean
            Get
                Return BlockType = "Calentamiento"
            End Get
        End Property
    End Class

    Private Shared Function BuildDefinitions() As Definitions
        Dim d As New Definitions()

        ' ---------------------------------------------------------------- Cuerpo completo
        d.Groups.Add(New GuestGroup With {
            .Key = "completo", .Title = "Cuerpo completo", .Description = "Un poco de todo: fuerza, ritmo y core.",
            .IconPaths = "<circle cx=""12"" cy=""5"" r=""2""/><path d=""M12 7v6M8 21l4-8 4 8M6 10l6-1 6 1""/>",
            .PairFinisher = {"Relevo: plancha y burpees", "Sentadilla isométrica espalda con espalda"},
            .GroupFinisher = {"Saltos de tijera al unísono", "Sentadilla isométrica en círculo"}})

        d.Workouts.Add(W("express", "completo", "Express sin material", "Cuerpo completo en cualquier sitio.", "Iniciación", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Movilidad articular general", "Calentamiento", 1, Nothing, 45, 5),
                  E("Salto de tijera", "Calentamiento", 1, Nothing, 40, 5),
                  E("Sentadilla al aire", "Calentamiento", 1, 10, Nothing, 5)),
            Block("Fuerza · cuerpo completo", "Fuerza",
                  E("Sentadilla al aire", "Fuerza", 3, 15, Nothing, 45),
                  E("Flexiones", "Fuerza", 3, 10, Nothing, 45),
                  E("Zancada alterna", "Fuerza", 3, 10, Nothing, 45)),
            Block("Circuito metabólico", "Metabolico",
                  E("Burpee", "Metabolico", 2, 8, Nothing, 30),
                  E("Mountain climbers", "Metabolico", 2, Nothing, 30, 30)),
            Block("Core", "Core",
                  E("Plancha frontal", "Core", 2, Nothing, 30, 20))))

        d.Workouts.Add(W("circuito", "completo", "Circuito total", "Estaciones seguidas con poco descanso: sudar sin parar.", "Intermedio", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Marcha en el sitio", "Calentamiento", 1, Nothing, 45, 5),
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5),
                  E("Zancada con rotación", "Calentamiento", 1, 8, Nothing, 5)),
            Block("Circuito total", "Metabolico",
                  E("Sentadilla con salto", "Fuerza", 3, 12, Nothing, 20),
                  E("Flexiones", "Fuerza", 3, 10, Nothing, 20),
                  E("Mountain climbers", "Metabolico", 3, Nothing, 30, 20),
                  E("Zancada alterna", "Fuerza", 3, 12, Nothing, 20),
                  E("Plank jacks", "Metabolico", 3, Nothing, 30, 40)),
            Block("Core", "Core",
                  E("Hollow hold", "Core", 2, Nothing, 25, 20),
                  E("Side plank dips", "Core", 2, 10, Nothing, 20))))

        d.Workouts.Add(W("mancuernas", "completo", "Full body con mancuernas", "Fuerza general con un par de mancuernas.", "Intermedio", "Mancuernas",
            Block("Calentamiento", "Calentamiento",
                  E("Movilidad articular general", "Calentamiento", 1, Nothing, 45, 5),
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5),
                  E("Sentadilla al aire", "Calentamiento", 1, 10, Nothing, 5)),
            Block("Fuerza · cuerpo completo", "Fuerza",
                  E("Sentadilla goblet", "Fuerza", 3, 12, Nothing, 60),
                  E("Remo con mancuerna", "Fuerza", 3, 10, Nothing, 60),
                  E("Press militar con mancuernas", "Fuerza", 3, 10, Nothing, 60),
                  E("Peso muerto rumano con mancuernas", "Fuerza", 3, 10, Nothing, 60)),
            Block("Circuito metabólico", "Metabolico",
                  E("Thruster con mancuernas", "Metabolico", 2, 10, Nothing, 30),
                  E("Swing con mancuerna", "Metabolico", 2, 15, Nothing, 30)),
            Block("Core", "Core",
                  E("Russian twist con mancuerna", "Core", 2, 20, Nothing, 25))))

        ' ---------------------------------------------------------------- Piernas
        d.Groups.Add(New GuestGroup With {
            .Key = "piernas", .Title = "Piernas y glúteos", .Description = "Fuerza y potencia de tren inferior para el take-off.",
            .IconPaths = "<path d=""M9 3v7l-2 11M15 3v7l2 11M9 10h6""/>",
            .PairFinisher = {"Sentadilla isométrica espalda con espalda", "Zancadas en espejo"},
            .GroupFinisher = {"Sentadilla isométrica en círculo", "Zancadas en cadena"}})

        d.Workouts.Add(W("piernas", "piernas", "Piernas y potencia", "Fuerza y explosividad de tren inferior.", "Intermedio", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Skipping suave", "Calentamiento", 1, Nothing, 40, 5),
                  E("Balanceo de pierna", "Calentamiento", 1, Nothing, 40, 5),
                  E("Movilidad de tobillo", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Fuerza · tren inferior", "Fuerza",
                  E("Sentadilla con salto", "Fuerza", 3, 10, Nothing, 60),
                  E("Zancada alterna", "Fuerza", 3, 12, Nothing, 50),
                  E("Peso muerto a una pierna", "Fuerza", 3, 8, Nothing, 45),
                  E("Elevación de talones", "Fuerza", 2, 20, Nothing, 40)),
            Block("Circuito metabólico", "Metabolico",
                  E("Jumping lunges", "Metabolico", 2, 12, Nothing, 30),
                  E("High knees", "Metabolico", 2, Nothing, 30, 30))))

        d.Workouts.Add(W("gluteos", "piernas", "Glúteos y estabilidad", "Cadera fuerte y rodillas estables, sin material.", "Todos los niveles", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Rotaciones de cadera", "Calentamiento", 1, Nothing, 40, 5),
                  E("Puente de glúteo", "Calentamiento", 1, 12, Nothing, 5),
                  E("Balanceo de pierna", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Glúteo y cadera", "Fuerza",
                  E("Puente de glúteo", "Fuerza", 3, 15, Nothing, 40),
                  E("Peso muerto a una pierna", "Fuerza", 3, 10, Nothing, 40),
                  E("Zancada alterna", "Fuerza", 3, 12, Nothing, 40),
                  E("Sentadilla al aire", "Fuerza", 3, 20, Nothing, 40)),
            Block("Estabilidad", "Core",
                  E("Bird dog", "Core", 2, 10, Nothing, 20),
                  E("Plancha lateral", "Core", 2, Nothing, 30, 20))))

        d.Workouts.Add(W("piernas-mancuernas", "piernas", "Pierna con mancuernas", "Más carga para ganar fuerza de verdad.", "Avanzado", "Mancuernas",
            Block("Calentamiento", "Calentamiento",
                  E("Movilidad de tobillo", "Calentamiento", 1, Nothing, 40, 5),
                  E("Sentadilla al aire", "Calentamiento", 1, 10, Nothing, 5),
                  E("Balanceo de pierna", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Fuerza · tren inferior", "Fuerza",
                  E("Sentadilla goblet", "Fuerza", 4, 10, Nothing, 60),
                  E("Zancadas con mancuernas", "Fuerza", 3, 10, Nothing, 60),
                  E("Peso muerto rumano con mancuernas", "Fuerza", 3, 10, Nothing, 60),
                  E("Sentadilla sumo con mancuerna", "Fuerza", 3, 12, Nothing, 50),
                  E("Curl femoral con mancuerna", "Fuerza", 2, 12, Nothing, 45)),
            Block("Circuito metabólico", "Metabolico",
                  E("Swing con mancuerna", "Metabolico", 2, 15, Nothing, 30),
                  E("Jumping lunges", "Metabolico", 2, 10, Nothing, 30))))

        ' ---------------------------------------------------------------- Core
        d.Groups.Add(New GuestGroup With {
            .Key = "core", .Title = "Core y abdominales", .Description = "Tronco fuerte y equilibrio para aguantar sobre la tabla.",
            .IconPaths = "<circle cx=""12"" cy=""12"" r=""8""/><circle cx=""12"" cy=""12"" r=""3.5""/>",
            .PairFinisher = {"Abdominales con choque de manos", "Plancha frente a frente con choque de manos"},
            .GroupFinisher = {"Abdominales en estrella", "Plancha en círculo con choque de manos"}})

        d.Workouts.Add(W("core", "core", "Core y estabilidad", "Tronco fuerte y equilibrio.", "Todos los niveles", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Gato-camello", "Calentamiento", 1, 8, Nothing, 5),
                  E("Rotaciones de cadera", "Calentamiento", 1, Nothing, 40, 5),
                  E("Puente de glúteo", "Calentamiento", 1, 12, Nothing, 5)),
            Block("Core y estabilidad", "Core",
                  E("Plancha frontal", "Core", 3, Nothing, 40, 25),
                  E("Dead bug", "Core", 3, 10, Nothing, 25),
                  E("Plancha lateral", "Core", 2, Nothing, 30, 20),
                  E("Bird dog", "Core", 2, 10, Nothing, 20),
                  E("Hollow hold", "Core", 2, Nothing, 25, 25)),
            Block("Fuerza · cadena posterior", "Fuerza",
                  E("Peso muerto a una pierna", "Fuerza", 3, 8, Nothing, 40),
                  E("Superman", "Fuerza", 3, 12, Nothing, 40))))

        d.Workouts.Add(W("antirotacion", "core", "Core anti-rotación", "Que el tronco no se mueva aunque todo lo demás sí.", "Intermedio", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Gato-camello", "Calentamiento", 1, 8, Nothing, 5),
                  E("Rotaciones de cadera", "Calentamiento", 1, Nothing, 40, 5),
                  E("Activación escapular", "Calentamiento", 1, 10, Nothing, 5)),
            Block("Anti-rotación", "Core",
                  E("Plancha con toque de hombro", "Core", 3, 20, Nothing, 25),
                  E("Plancha lateral", "Core", 3, Nothing, 30, 20),
                  E("Dead bug", "Core", 3, 12, Nothing, 25),
                  E("Bird dog", "Core", 3, 10, Nothing, 20)),
            Block("Final", "Metabolico",
                  E("Mountain climber lento", "Core", 2, 16, Nothing, 25),
                  E("Plank jacks", "Metabolico", 2, Nothing, 30, 30))))

        d.Workouts.Add(W("abdominales", "core", "Abdominales exprés", "Abdominales de principio a fin.", "Intermedio", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Marcha en el sitio", "Calentamiento", 1, Nothing, 45, 5),
                  E("Gato-camello", "Calentamiento", 1, 8, Nothing, 5)),
            Block("Abdominales", "Core",
                  E("Sit-up", "Core", 3, 15, Nothing, 20),
                  E("Elevación de piernas", "Core", 3, 12, Nothing, 20),
                  E("V-up", "Core", 3, 10, Nothing, 25),
                  E("Hollow hold", "Core", 3, Nothing, 25, 25),
                  E("Superman hold", "Core", 2, Nothing, 30, 20))))

        ' ---------------------------------------------------------------- Tren superior
        d.Groups.Add(New GuestGroup With {
            .Key = "superior", .Title = "Tren superior y remada", .Description = "Espalda, hombros y brazos para remar más y mejor.",
            .IconPaths = "<path d=""M4 9v6M7 6.5v11M17 6.5v11M20 9v6M7 12h10""/>",
            .PairFinisher = {"Tirón isométrico de manos", "Flexiones con choque de manos"},
            .GroupFinisher = {"Plancha en círculo con choque de manos", "Ola de burpees"}})

        d.Workouts.Add(W("remada", "superior", "Espalda para la remada", "Tirón y hombros sanos para aguantar más remando.", "Intermedio", "Mancuernas",
            Block("Calentamiento", "Calentamiento",
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5),
                  E("Activación escapular", "Calentamiento", 1, 10, Nothing, 5),
                  E("Gato-camello", "Calentamiento", 1, 8, Nothing, 5)),
            Block("Tirón y espalda", "Fuerza",
                  E("Remo con mancuerna", "Fuerza", 4, 10, Nothing, 60),
                  E("Pájaro con mancuernas", "Fuerza", 3, 12, Nothing, 45),
                  E("Remo con mancuernas a una mano", "Fuerza", 3, 10, Nothing, 50),
                  E("Superman", "Fuerza", 3, 12, Nothing, 40)),
            Block("Core", "Core",
                  E("Remada en superman", "Core", 2, Nothing, 40, 25),
                  E("Plancha frontal", "Core", 2, Nothing, 40, 20))))

        d.Workouts.Add(W("empuje", "superior", "Empuje sin material", "Pecho, hombros y tríceps solo con tu peso.", "Todos los niveles", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5),
                  E("Activación escapular", "Calentamiento", 1, 10, Nothing, 5),
                  E("Marcha en el sitio", "Calentamiento", 1, Nothing, 45, 5)),
            Block("Empuje", "Fuerza",
                  E("Flexiones", "Fuerza", 4, 10, Nothing, 50),
                  E("Pike push-up", "Fuerza", 3, 8, Nothing, 50),
                  E("Flexiones diamante", "Fuerza", 3, 8, Nothing, 50),
                  E("Shoulder taps", "Fuerza", 3, 20, Nothing, 40),
                  E("Superman", "Fuerza", 3, 12, Nothing, 40)),
            Block("Circuito metabólico", "Metabolico",
                  E("Plank jacks", "Metabolico", 2, Nothing, 30, 30),
                  E("Burpee", "Metabolico", 2, 8, Nothing, 30))))

        d.Workouts.Add(W("hombros", "superior", "Hombros y brazos", "Hombros fuertes y brazos con mancuernas.", "Intermedio", "Mancuernas",
            Block("Calentamiento", "Calentamiento",
                  E("Movilidad articular general", "Calentamiento", 1, Nothing, 45, 5),
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5),
                  E("Activación escapular", "Calentamiento", 1, 10, Nothing, 5)),
            Block("Hombros y brazos", "Fuerza",
                  E("Press militar con mancuernas", "Fuerza", 3, 10, Nothing, 60),
                  E("Elevaciones laterales", "Fuerza", 3, 12, Nothing, 45),
                  E("Curl de bíceps con mancuernas", "Fuerza", 3, 12, Nothing, 45),
                  E("Curl martillo", "Fuerza", 3, 10, Nothing, 45),
                  E("Push press con mancuernas", "Fuerza", 3, 8, Nothing, 60)),
            Block("Core", "Core",
                  E("Russian twist con mancuerna", "Core", 2, 20, Nothing, 25))))

        ' ---------------------------------------------------------------- Cardio
        d.Groups.Add(New GuestGroup With {
            .Key = "cardio", .Title = "Cardio y HIIT", .Description = "Pulsaciones arriba: fondo para aguantar series largas.",
            .IconPaths = "<path d=""M3 12h4l2-5 4 10 2-5h6""/>",
            .PairFinisher = {"Relevo: plancha y burpees", "Mountain climbers en espejo"},
            .GroupFinisher = {"Relevo de mountain climbers", "Ola de burpees"}})

        d.Workouts.Add(W("hiit", "cardio", "HIIT sin material", "Intervalos cortos e intensos con poco descanso.", "Intermedio", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Marcha en el sitio", "Calentamiento", 1, Nothing, 45, 5),
                  E("Salto de tijera", "Calentamiento", 1, Nothing, 40, 5),
                  E("Skipping suave", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Intervalos 1", "Metabolico",
                  E("High knees", "Metabolico", 4, Nothing, 20, 10),
                  E("Mountain climbers", "Metabolico", 4, Nothing, 20, 10)),
            Block("Intervalos 2", "Metabolico",
                  E("Burpee", "Metabolico", 4, 6, Nothing, 15),
                  E("Jumping lunges", "Metabolico", 4, 10, Nothing, 15)),
            Block("Core", "Core",
                  E("Plancha frontal", "Core", 2, Nothing, 30, 20))))

        d.Workouts.Add(W("comba", "cardio", "Cardio con comba", "Ritmo, coordinación y pies rápidos.", "Todos los niveles", "Comba",
            Block("Calentamiento", "Calentamiento",
                  E("Comba suave", "Calentamiento", 1, Nothing, 60, 5),
                  E("Movilidad de tobillo", "Calentamiento", 1, Nothing, 40, 5),
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Comba por intervalos", "Metabolico",
                  E("Comba rápida", "Metabolico", 4, Nothing, 40, 20),
                  E("Comba cruzada", "Metabolico", 3, Nothing, 30, 30),
                  E("Comba doble", "Metabolico", 3, Nothing, 20, 40)),
            Block("Circuito", "Metabolico",
                  E("Sentadilla con salto", "Fuerza", 2, 12, Nothing, 30),
                  E("Mountain climbers", "Metabolico", 2, Nothing, 30, 30)),
            Block("Core", "Core",
                  E("Hollow hold", "Core", 2, Nothing, 25, 20))))

        d.Workouts.Add(W("resistencia", "cardio", "Resistencia en circuito", "Un circuito largo a ritmo constante.", "Todos los niveles", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Marcha en el sitio", "Calentamiento", 1, Nothing, 45, 5),
                  E("Talones al glúteo", "Calentamiento", 1, Nothing, 40, 5),
                  E("Rodillas al pecho", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Circuito largo", "Metabolico",
                  E("Sentadilla al aire", "Fuerza", 3, 20, Nothing, 15),
                  E("Plank jacks", "Metabolico", 3, Nothing, 30, 15),
                  E("Zancada alterna", "Fuerza", 3, 16, Nothing, 15),
                  E("High knees", "Metabolico", 3, Nothing, 30, 15),
                  E("Flexiones", "Fuerza", 3, 10, Nothing, 15),
                  E("Mountain climbers", "Metabolico", 3, Nothing, 30, 60)),
            Block("Core", "Core",
                  E("Plancha lateral", "Core", 2, Nothing, 30, 20))))

        ' ---------------------------------------------------------------- Boxeo
        d.Groups.Add(New GuestGroup With {
            .Key = "boxeo", .Title = "Boxeo", .Description = "Sombra, ritmo y acondicionamiento sin saco.",
            .IconPaths = "<path d=""M7.5 12.5V8.8c0-2 1.4-3.3 3.4-3.3h2c2 0 3.3 1.3 3.3 3.3v4.4c0 1.4-.6 2.4-1.9 2.9l-3.8 1.4c-1.7.6-3-.4-3-2.2z""/><path d=""M10.5 5.5v6M13.2 5.5v5.5""/>",
            .PairFinisher = {"Sombra en espejo", "Relevo: plancha y burpees"},
            .GroupFinisher = {"Sombra con líder", "Saltos de tijera al unísono"}})

        d.Workouts.Add(W("boxeo", "boxeo", "Boxeo y cardio", "Sombra, ritmo y acondicionamiento.", "Todos los niveles", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Marcha en el sitio", "Calentamiento", 1, Nothing, 45, 5),
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5),
                  E("Skipping suave", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Boxeo · técnica y guardia", "Boxeo",
                  E("Sombra jab-cross", "Boxeo", 2, Nothing, 120, 45),
                  E("Combinaciones 1-2-3-2", "Boxeo", 2, Nothing, 120, 45),
                  E("Trabajo de pies", "Boxeo", 2, Nothing, 90, 45)),
            Block("Circuito metabólico", "Metabolico",
                  E("Burpee", "Metabolico", 2, 8, Nothing, 30),
                  E("High knees", "Metabolico", 2, Nothing, 30, 30)),
            Block("Core", "Core",
                  E("Plancha con toque de hombro", "Core", 2, 20, Nothing, 25))))

        d.Workouts.Add(W("boxeo-tecnica", "boxeo", "Técnica y defensa", "Pies, combinaciones y esquivas a ritmo controlado.", "Iniciación", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Marcha en el sitio", "Calentamiento", 1, Nothing, 45, 5),
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5),
                  E("Rotaciones de cadera", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Boxeo · técnica", "Boxeo",
                  E("Trabajo de pies", "Boxeo", 3, Nothing, 90, 45),
                  E("Sombra 1-2-3", "Boxeo", 3, Nothing, 120, 45),
                  E("Defensa slip-roll", "Boxeo", 3, Nothing, 90, 45),
                  E("Sombra con desplazamiento", "Boxeo", 2, Nothing, 120, 45)),
            Block("Core", "Core",
                  E("Plancha frontal", "Core", 2, Nothing, 30, 20),
                  E("Side plank dips", "Core", 2, 10, Nothing, 20))))

        d.Workouts.Add(W("boxeo-potencia", "boxeo", "Ráfagas y potencia", "Golpes rápidos y explosivos con trabajo metabólico.", "Avanzado", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Salto de tijera", "Calentamiento", 1, Nothing, 40, 5),
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5),
                  E("Skipping suave", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Boxeo · potencia", "Boxeo",
                  E("Ráfagas de 10 golpes", "Boxeo", 4, Nothing, 30, 30),
                  E("Combinaciones 1-2-3-2", "Boxeo", 3, Nothing, 90, 45),
                  E("Sombra jab-cross", "Boxeo", 2, Nothing, 120, 45)),
            Block("Circuito metabólico", "Metabolico",
                  E("Burpee", "Metabolico", 3, 8, Nothing, 30),
                  E("Mountain climbers", "Metabolico", 3, Nothing, 30, 30)),
            Block("Core", "Core",
                  E("V-up", "Core", 2, 10, Nothing, 25))))

        ' ---------------------------------------------------------------- Surf y movilidad
        d.Groups.Add(New GuestGroup With {
            .Key = "surf", .Title = "Surf y movilidad", .Description = "Pop-up, equilibrio y estiramientos para el agua.",
            .IconPaths = "<path d=""M2 16c2 0 2-1.5 4-1.5S8 16 10 16s2-1.5 4-1.5 2 1.5 4 1.5 2-1.5 4-1.5""/><path d=""M5 12c1.5-4 5-7 10-7-2 2-3 4.5-3 7""/>",
            .PairFinisher = {"Pop-up sincronizado", "Estiramiento asistido en pareja"},
            .GroupFinisher = {"Pop-up en grupo a la señal", "Estiramiento en círculo"}})

        d.Workouts.Add(W("popup", "surf", "Pop-up y equilibrio", "Levantarse rápido en la tabla y mantener la postura.", "Todos los niveles", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Movilidad articular general", "Calentamiento", 1, Nothing, 45, 5),
                  E("Rotaciones de cadera", "Calentamiento", 1, Nothing, 40, 5),
                  E("Movilidad de tobillo", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Pop-up y postura", "Fuerza",
                  E("Pop-up en el suelo", "Fuerza", 4, 8, Nothing, 40),
                  E("Postura de surf isométrica", "Fuerza", 3, Nothing, 30, 30),
                  E("Sentadilla con salto", "Fuerza", 3, 10, Nothing, 45),
                  E("Peso muerto a una pierna", "Fuerza", 3, 8, Nothing, 40)),
            Block("Remada y tronco", "Core",
                  E("Remada en superman", "Core", 3, Nothing, 40, 30),
                  E("Plancha lateral", "Core", 2, Nothing, 30, 20),
                  E("Dead bug", "Core", 2, 10, Nothing, 20))))

        d.Workouts.Add(W("movilidad", "surf", "Movilidad y estiramientos", "Caderas, espalda y hombros sueltos. Ideal tras el baño o en días de descanso.", "Todos los niveles", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Marcha en el sitio", "Calentamiento", 1, Nothing, 45, 5),
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Movilidad", "Movilidad",
                  E("Gato-camello", "Calentamiento", 2, 8, Nothing, 10),
                  E("Apertura torácica en cuadrupedia", "Movilidad", 2, 8, Nothing, 10),
                  E("Estiramiento de flexores de cadera", "Movilidad", 2, Nothing, 40, 10),
                  E("Estiramiento de isquios", "Movilidad", 2, Nothing, 40, 10),
                  E("Rotación torácica tumbado", "Movilidad", 2, 8, Nothing, 10),
                  E("Postura del niño con alcance lateral", "Movilidad", 2, Nothing, 40, 10),
                  E("Movilidad de tobillo", "Calentamiento", 2, Nothing, 40, 10))))

        ' Comprobación al arrancar: todos los entrenamientos se pueden construir con cualquier opción.
        For Each def In d.Workouts
            For Each people In {1, 2, 3}
                Materialize(def, New GuestOptions With {.People = people}, d)
            Next
        Next
        Return d
    End Function

    ' =====================================================================================
    ' Adaptación (personas + duración) y construcción
    ' =====================================================================================

    Private Shared Function Materialize(def As WorkoutDef, options As GuestOptions) As GuestWorkout
        Return Materialize(def, options, _data.Value)
    End Function

    Private Shared Function Materialize(def As WorkoutDef, options As GuestOptions, data As Definitions) As GuestWorkout
        Dim blocks = def.Blocks.Select(Function(b) New WorkBlock With {
            .Title = b.Title, .BlockType = b.BlockType,
            .Exercises = b.Exercises.Select(Function(x) x.Clone()).ToList()}).ToList()

        If options.People >= 2 Then
            ApplyTeam(blocks, def, options.People, data)
        End If
        FitDuration(blocks, options.Minutes * 60)

        Return Build(def, blocks, options)
    End Function

    Private Shared Function Lookup(name As String, category As String) As ExerciseCatalogItem
        Dim source = SeedLookup.Value.FirstOrDefault(Function(c) String.Equals(c.Name, name, StringComparison.Ordinal) AndAlso
                                                                 String.Equals(c.Category, category, StringComparison.Ordinal))
        If source Is Nothing Then
            source = _extras.Value.FirstOrDefault(Function(c) String.Equals(c.Name, name, StringComparison.Ordinal) AndAlso
                                                              String.Equals(c.Category, category, StringComparison.Ordinal))
        End If
        Return source
    End Function

    Private Shared ReadOnly SeedLookup As New Lazy(Of List(Of ExerciseCatalogItem))(AddressOf SeedExercises.All)

    Private Shared Function SourceOf(ref As ExerciseRef) As ExerciseCatalogItem
        Return If(ref.Item, Lookup(ref.Name, ref.Category))
    End Function

    Private Shared Function IsTimed(ref As ExerciseRef) As Boolean
        Dim source = SourceOf(ref)
        Return source IsNot Nothing AndAlso source.MetricType = "time"
    End Function

    ''' <summary>Cambia ejercicios por su versión sincronizada y añade un bloque final en equipo.</summary>
    Private Shared Sub ApplyTeam(blocks As List(Of WorkBlock), def As WorkoutDef, people As Integer, data As Definitions)
        Dim index = If(people = 2, 0, 1)
        Dim category = If(people = 2, Pair, Team)
        Dim used As New HashSet(Of String)(StringComparer.Ordinal)

        For Each wb In blocks.Where(Function(b) Not b.IsWarmup)
            For i = 0 To wb.Exercises.Count - 1
                Dim ref = wb.Exercises(i)
                Dim swaps As String() = Nothing
                If Not TeamSwaps.TryGetValue(ref.Name, swaps) OrElse swaps(index) Is Nothing OrElse used.Contains(swaps(index)) Then Continue For
                wb.Exercises(i) = TeamRef(swaps(index), category, ref.Sets, ref.Rest)
                used.Add(swaps(index))
            Next
        Next

        Dim grp = data.Groups.First(Function(g) g.Key = def.GroupKey)
        Dim pool = If(people = 2, grp.PairFinisher, grp.GroupFinisher).Where(Function(n) Not used.Contains(n)).ToList()
        If pool.Count < 2 Then
            ' Si los del grupo ya salen en el entrenamiento, se completa con otros del mismo tipo.
            pool.AddRange(_extras.Value.Where(Function(x) x.Category = category AndAlso Not used.Contains(x.Name) AndAlso Not pool.Contains(x.Name)).
                          Select(Function(x) x.Name).Take(2 - pool.Count))
        End If
        Dim finisher As New WorkBlock With {
            .Title = If(people = 2, "En pareja · sincronizados", "En grupo · sincronizados"),
            .BlockType = category,
            .IsTeam = True
        }
        For Each name In pool.Take(2)
            finisher.Exercises.Add(TeamRef(name, category, 2, 30))
        Next
        blocks.Add(finisher)
    End Sub

    Private Shared Function TeamRef(name As String, category As String, sets As Integer, rest As Integer) As ExerciseRef
        Dim source = Lookup(name, category)
        Return New ExerciseRef With {
            .Name = name, .Category = category, .Sets = Math.Max(1, sets), .Rest = WorkoutGenerator.ClampRest(rest),
            .Reps = If(source.MetricType = "time", Nothing, source.DefaultReps),
            .Seconds = If(source.MetricType = "time", source.DefaultSeconds, Nothing)
        }
    End Function

    ''' <summary>Trabajo + descansos de las series + descansos entre bloques (0.97: 2 min por defecto).</summary>
    Private Shared Function TotalSeconds(blocks As List(Of WorkBlock)) As Integer
        Return blocks.Sum(Function(b) b.Exercises.Sum(Function(x) x.TotalSeconds(IsTimed(x)))) +
            Math.Max(0, blocks.Count - 1) * WorkoutGenerator.DefaultBlockRestSeconds
    End Function

    ''' <summary>
    ''' Ajusta el entrenamiento a la duración objetivo: primero series, luego ejercicios y por último
    ''' bloques. El calentamiento solo se recorta en las sesiones muy cortas; el bloque en equipo se mantiene.
    ''' </summary>
    Private Shared Sub FitDuration(blocks As List(Of WorkBlock), targetSeconds As Integer)
        If targetSeconds <= 0 Then Return
        Const MaxSets As Integer = 6
        Const Margin As Integer = 60

        If targetSeconds <= 10 * 60 Then
            For Each warm In blocks.Where(Function(b) b.IsWarmup)
                If warm.Exercises.Count > 2 Then warm.Exercises.RemoveRange(2, warm.Exercises.Count - 2)
            Next
        End If

        ' Demasiado largo: quitar series, después ejercicios y después bloques.
        Dim guard = 0
        While TotalSeconds(blocks) > targetSeconds + Margin AndAlso guard < 500
            guard += 1
            Dim candidates = blocks.Where(Function(b) Not b.IsWarmup).SelectMany(Function(b) b.Exercises).Where(Function(x) x.Sets > 1).ToList()
            If candidates.Count > 0 Then
                Dim topSets = candidates.Max(Function(x) x.Sets)
                candidates.Last(Function(x) x.Sets = topSets).Sets -= 1
                Continue While
            End If
            Dim biggest = blocks.Where(Function(b) Not b.IsWarmup AndAlso b.Exercises.Count > 1).
                OrderByDescending(Function(b) b.Exercises.Count).ThenByDescending(Function(b) blocks.IndexOf(b)).FirstOrDefault()
            If biggest IsNot Nothing Then
                biggest.Exercises.RemoveAt(biggest.Exercises.Count - 1)
                Continue While
            End If
            Dim removable = blocks.Where(Function(b) Not b.IsWarmup AndAlso Not b.IsTeam).ToList()
            If removable.Count > 1 Then
                blocks.Remove(removable.Last())
                Continue While
            End If
            Dim warmup = blocks.FirstOrDefault(Function(b) b.IsWarmup AndAlso b.Exercises.Count > 1)
            If warmup IsNot Nothing Then
                warmup.Exercises.RemoveAt(warmup.Exercises.Count - 1)
                Continue While
            End If
            Exit While
        End While

        If TotalSeconds(blocks) >= targetSeconds - Margin Then Return

        ' Demasiado corto. En sesiones largas, vuelta a la calma con estiramientos al final.
        If targetSeconds >= 45 * 60 AndAlso Not blocks.Any(Function(b) b.BlockType = "Movilidad") Then
            Dim cooldown As New WorkBlock With {.Title = "Vuelta a la calma", .BlockType = "Movilidad", .IsFixed = True}
            For Each name In {"Estiramiento de flexores de cadera", "Estiramiento de isquios", "Postura del niño con alcance lateral", "Rotación torácica tumbado"}
                Dim source = Lookup(name, "Movilidad")
                cooldown.Exercises.Add(New ExerciseRef With {
                    .Name = name, .Category = "Movilidad", .Sets = 1, .Rest = 10,
                    .Reps = If(source.MetricType = "time", Nothing, source.DefaultReps),
                    .Seconds = If(source.MetricType = "time", source.DefaultSeconds, Nothing)})
            Next
            blocks.Add(cooldown)
        End If

        ' Después, más series (primero a los que tienen menos) y, si no basta, otra vuelta de los bloques principales.
        AddSets(blocks, targetSeconds, Margin, MaxSets)
        Dim sources = blocks.Where(Function(b) Not b.IsWarmup AndAlso Not b.IsTeam AndAlso Not b.IsFixed).ToList()
        Dim extra = 0
        While TotalSeconds(blocks) < targetSeconds - Margin AndAlso sources.Count > 0 AndAlso extra < 6
            Dim source = sources(extra Mod sources.Count)
            Dim again As New WorkBlock With {
                .Title = source.Title & " · otra vuelta", .BlockType = source.BlockType,
                .Exercises = source.Exercises.Select(Function(x)
                                                         Dim copy = x.Clone()
                                                         copy.Sets = 1
                                                         Return copy
                                                     End Function).ToList()}
            blocks.Insert(blocks.IndexOf(source) + 1, again)
            ' Si la vuelta entera no cabe, se quitan ejercicios por el final.
            While again.Exercises.Count > 1 AndAlso TotalSeconds(blocks) > targetSeconds + Margin
                again.Exercises.RemoveAt(again.Exercises.Count - 1)
            End While
            If TotalSeconds(blocks) > targetSeconds + Margin Then
                blocks.Remove(again)
                Exit While
            End If
            AddSets(blocks, targetSeconds, Margin, MaxSets)
            extra += 1
        End While
    End Sub

    Private Shared Sub AddSets(blocks As List(Of WorkBlock), targetSeconds As Integer, margin As Integer, maxSets As Integer)
        Dim guard = 0
        While TotalSeconds(blocks) < targetSeconds - margin AndAlso guard < 500
            guard += 1
            Dim remaining = targetSeconds + margin - TotalSeconds(blocks)
            Dim pick = blocks.Where(Function(b) Not b.IsWarmup AndAlso Not b.IsFixed).SelectMany(Function(b) b.Exercises).
                Where(Function(x) x.Sets < maxSets).
                Select(Function(x) New With {.Ref = x, .Cost = x.TotalSeconds(IsTimed(x)) \ Math.Max(1, x.Sets)}).
                Where(Function(c) c.Cost <= remaining).
                OrderBy(Function(c) c.Ref.Sets).ThenBy(Function(c) c.Cost).FirstOrDefault()
            If pick Is Nothing Then Exit While
            pick.Ref.Sets += 1
        End While
    End Sub

    Private Shared Function Build(def As WorkoutDef, blocks As List(Of WorkBlock), options As GuestOptions) As GuestWorkout
        Dim result As New GuestWorkout With {
            .Key = def.Key, .GroupKey = def.GroupKey, .Title = def.Title, .Focus = def.Focus, .Level = def.Level,
            .EquipmentText = def.Equipment, .Options = options,
            .IncludesBoxing = blocks.Any(Function(b) b.BlockType = "Boxeo")
        }
        Dim blockOrder = 0
        Dim exerciseId = 0
        For Each ref In blocks.Where(Function(b) b.Exercises.Count > 0)
            blockOrder += 1
            Dim trainingBlock As New TrainingBlock With {
                .BlockOrder = blockOrder,
                .Title = ref.Title,
                .BlockType = ref.BlockType,
                .Rounds = ref.Exercises.Select(Function(x) x.Sets).DefaultIfEmpty(1).Max(),
                .RestSeconds = ref.Exercises.Select(Function(x) x.Rest).DefaultIfEmpty(0).Max()
            }
            Dim exerciseOrder = 0
            For Each item In ref.Exercises
                Dim source = SourceOf(item)
                If source Is Nothing Then
                    Throw New InvalidOperationException("Entrenamiento de invitado '" & def.Key & "': no existe el ejercicio '" & item.Name & "' (" & item.Category & ").")
                End If
                Dim timed = source.MetricType = "time"
                If (timed AndAlso item.Seconds.GetValueOrDefault() <= 0) OrElse (Not timed AndAlso item.Reps.GetValueOrDefault() <= 0) Then
                    Throw New InvalidOperationException("Entrenamiento de invitado '" & def.Key & "': '" & item.Name & "' se mide en " & If(timed, "segundos", "repeticiones") & ".")
                End If
                Dim equipment = If(item.EquipmentText, If(source.EquipmentMask = 0, "", def.Equipment))
                If IsTeam(source) Then equipment = If(source.Category = Pair, "En pareja", "En grupo")
                exerciseOrder += 1
                exerciseId += 1
                trainingBlock.Exercises.Add(New TrainingExercise With {
                    .TrainingExerciseId = exerciseId,
                    .ExerciseOrder = exerciseOrder,
                    .Name = source.Name,
                    .MetricType = source.MetricType,
                    .Sets = Math.Max(1, item.Sets),
                    .Reps = If(timed, Nothing, item.Reps),
                    .Seconds = If(timed, item.Seconds, Nothing),
                    .RestSeconds = Math.Max(0, item.Rest),
                    .Instructions = source.Instructions,
                    .EquipmentText = equipment
                })
            Next
            result.Blocks.Add(trainingBlock)
        Next
        Return result
    End Function

    ' ---- Ayudantes de definición ----

    Private Shared Function E(name As String, category As String, sets As Integer, reps As Integer?, seconds As Integer?, rest As Integer) As ExerciseRef
        Return New ExerciseRef With {.Name = name, .Category = category, .Sets = sets, .Reps = reps, .Seconds = seconds, .Rest = rest}
    End Function

    Private Shared Function Block(title As String, blockType As String, ParamArray exercises As ExerciseRef()) As BlockRef
        Return New BlockRef With {.Title = title, .BlockType = blockType, .Exercises = exercises}
    End Function

    Private Shared Function W(key As String, groupKey As String, title As String, focus As String, level As String, equipment As String,
                              ParamArray blocks As BlockRef()) As WorkoutDef
        Return New WorkoutDef With {.Key = key, .GroupKey = groupKey, .Title = title, .Focus = focus, .Level = level, .Equipment = equipment, .Blocks = blocks}
    End Function

End Class
