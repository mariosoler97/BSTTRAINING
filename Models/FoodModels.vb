Imports System.Globalization

' Modelos de MA'S FOOD TRACKER (registro de comidas y macros).

''' <summary>Comidas del día (FoodEntries.Meal).</summary>
Public NotInheritable Class FoodMeals

    Private Sub New()
    End Sub

    Public Const Breakfast As Integer = 1
    Public Const Lunch As Integer = 2
    Public Const Dinner As Integer = 3
    Public Const Snacks As Integer = 4

    Public Shared ReadOnly All As Integer() = {Breakfast, Lunch, Dinner, Snacks}

    Public Shared Function IsValid(meal As Integer) As Boolean
        Return meal >= Breakfast AndAlso meal <= Snacks
    End Function

    Public Shared Function Name(meal As Integer) As String
        Select Case meal
            Case Breakfast : Return "Desayuno"
            Case Lunch : Return "Comida"
            Case Dinner : Return "Cena"
            Case Snacks : Return "Aperitivos"
            Case Else : Return ""
        End Select
    End Function

    Public Shared Function IconUrl(meal As Integer) As String
        Select Case meal
            Case Breakfast : Return AppAssets.Url("~/Content/Images/food-meal-breakfast.png")
            Case Lunch : Return AppAssets.Url("~/Content/Images/food-meal-lunch.png")
            Case Dinner : Return AppAssets.Url("~/Content/Images/food-meal-dinner.png")
            Case Snacks : Return AppAssets.Url("~/Content/Images/food-meal-snacks.png")
            Case Else : Return ""
        End Select
    End Function

    ''' <summary>Comida que toca según la hora (para abrir el buscador en la adecuada).</summary>
    Public Shared Function ForHour(hour As Integer) As Integer
        If hour < 11 Then Return Breakfast
        If hour < 16 Then Return Lunch
        If hour < 19 Then Return Snacks
        Return Dinner
    End Function

End Class

''' <summary>
''' Producto o alimento con sus valores por 100 g. Key lo identifica en el cliente:
''' "g:clave" (lista propia GenericFoods), "off:código" (Open Food Facts) o "p:id" (guardado en FoodProducts).
''' </summary>
Public Class FoodProduct
    Public Property Key As String
    Public Property FoodProductId As Integer
    ''' <summary>off, generic o custom.</summary>
    Public Property Source As String
    Public Property SourceKey As String
    Public Property Barcode As String
    Public Property Name As String
    Public Property Brand As String
    Public Property Kcal As Decimal
    Public Property Protein As Decimal
    Public Property Carbs As Decimal
    Public Property Fat As Decimal
    Public Property Sugar As Decimal?
    Public Property Fiber As Decimal?
    Public Property Salt As Decimal?
    ''' <summary>Gramos de una ración o unidad (Nothing si no se conoce).</summary>
    Public Property ServingGrams As Decimal?
    Public Property ServingText As String
    Public Property UpdatedAt As DateTime
    ''' <summary>Veces que el usuario lo ha apuntado (solo en sus propias búsquedas; 0 si no se ha calculado).</summary>
    Public Property UseCount As Integer
    ''' <summary>Gramos de la última vez que el usuario lo apuntó (Nothing si nunca; solo para él).</summary>
    Public Property LastGrams As Decimal?
End Class

''' <summary>Alimento apuntado en un día. Los valores son los de la cantidad (copia, no cambian si cambia el producto).</summary>
Public Class FoodEntry
    Public Property FoodEntryId As Integer
    Public Property EntryDate As Date
    Public Property Meal As Integer
    Public Property FoodProductId As Integer?
    Public Property Name As String
    Public Property Brand As String
    Public Property Grams As Decimal
    Public Property Kcal As Decimal
    Public Property Protein As Decimal
    Public Property Carbs As Decimal
    Public Property Fat As Decimal
    ''' <summary>Fibra, azúcares y sal de la cantidad (0.114); Nothing si el producto no los tenía.</summary>
    Public Property Fiber As Decimal?
    Public Property Sugar As Decimal?
    Public Property Salt As Decimal?

    Public ReadOnly Property GramsText As String
        Get
            Return FoodFormat.Grams(Grams)
        End Get
    End Property
End Class

''' <summary>Suma de kcal y macros (de un día o de una comida).</summary>
Public Class FoodTotals
    Public Property Kcal As Decimal
    Public Property Protein As Decimal
    Public Property Carbs As Decimal
    Public Property Fat As Decimal
    Public Property EntryCount As Integer
    ''' <summary>Fibra, azúcares y sal (0.114) de lo que tiene el dato; ExtrasCount = cuántos lo tienen.</summary>
    Public Property Fiber As Decimal
    Public Property Sugar As Decimal
    Public Property Salt As Decimal
    Public Property ExtrasCount As Integer

    Public Sub Add(entry As FoodEntry)
        Kcal += entry.Kcal
        Protein += entry.Protein
        Carbs += entry.Carbs
        Fat += entry.Fat
        EntryCount += 1
        If entry.Fiber.HasValue OrElse entry.Sugar.HasValue OrElse entry.Salt.HasValue Then
            ExtrasCount += 1
            Fiber += entry.Fiber.GetValueOrDefault()
            Sugar += entry.Sugar.GetValueOrDefault()
            Salt += entry.Salt.GetValueOrDefault()
        End If
    End Sub
End Class

''' <summary>Objetivo diario del usuario (FoodGoals). IsDefault = aún no lo ha configurado.</summary>
Public Class FoodGoal
    Public Property DailyKcal As Integer = 2000
    Public Property ProteinPct As Integer = 25
    Public Property CarbsPct As Integer = 50
    Public Property FatPct As Integer = 25
    Public Property SubtractExercise As Boolean = True
    Public Property IsDefault As Boolean

    Public ReadOnly Property ProteinGrams As Integer
        Get
            Return CInt(Math.Round(DailyKcal * ProteinPct / 100.0 / 4.0))
        End Get
    End Property

    Public ReadOnly Property CarbsGrams As Integer
        Get
            Return CInt(Math.Round(DailyKcal * CarbsPct / 100.0 / 4.0))
        End Get
    End Property

    Public ReadOnly Property FatGrams As Integer
        Get
            Return CInt(Math.Round(DailyKcal * FatPct / 100.0 / 9.0))
        End Get
    End Property
End Class

''' <summary>Ejercicio hecho en BST Training un día (entrenamiento o surf), con sus calorías estimadas.</summary>
Public Class FoodExerciseItem
    Public Property Kind As String
    Public Property Title As String
    Public Property Minutes As Integer
    Public Property Calories As Integer
End Class

''' <summary>Casilla del calendario de comidas.</summary>
Public Class FoodCalendarCell
    Public Property CellDate As Date
    Public Property InMonth As Boolean
    Public Property IsToday As Boolean
    Public Property IsFuture As Boolean
    Public Property Kcal As Integer
    Public Property ExerciseKcal As Integer
    Public Property HasEntries As Boolean
    ''' <summary>Cheat day (0.105): cuenta como FoodService.CheatDayKcal.</summary>
    Public Property IsCheat As Boolean
    ''' <summary>Objetivo del día con el ejercicio sumado si el usuario lo resta.</summary>
    Public Property Budget As Integer
    ''' <summary>Macros del día (0 en un cheat day, que no las cuenta).</summary>
    Public Property Protein As Decimal
    Public Property Carbs As Decimal
    Public Property Fat As Decimal

    ''' <summary>ok: dentro del objetivo (del 60 % al 110 %); low: muy por debajo; high: por encima; "" sin datos.</summary>
    Public ReadOnly Property Status As String
        Get
            If Not HasEntries OrElse Budget <= 0 Then Return ""
            Dim ratio = Kcal / CDbl(Budget)
            If ratio > 1.1 Then Return "high"
            If ratio < 0.6 Then Return "low"
            Return "ok"
        End Get
    End Property
End Class

''' <summary>Resumen de varios días (una semana o un mes) del calendario de comidas (0.107).</summary>
Public Class FoodPeriodSummary
    ''' <summary>Días con algo apuntado o cheat day.</summary>
    Public Property LoggedDays As Integer
    Public Property CheatDays As Integer
    Public Property DaysOnTarget As Integer
    Public Property DaysOver As Integer
    Public Property AverageKcal As Integer
    ''' <summary>Días que cuentan en la media de macros (con algo apuntado y sin cheat day).</summary>
    Public Property MacroDays As Integer
    Public Property AverageProtein As Decimal
    Public Property AverageCarbs As Decimal
    Public Property AverageFat As Decimal
    Public Property ExerciseKcal As Integer
    ''' <summary>Cómo ha ido (elige el gato): empty, great, sweet, active u ok.</summary>
    Public Property Mood As String = "empty"
End Class

''' <summary>Racha de días seguidos con algo apuntado o cheat day (0.108).</summary>
Public Class FoodStreak
    ''' <summary>Días seguidos hasta hoy (o hasta ayer si hoy aún no hay nada).</summary>
    Public Property Current As Integer
    Public Property Best As Integer
    ''' <summary>Hoy ya está apuntado (si no, la racha sigue viva pero hay que apuntar hoy).</summary>
    Public Property TodayLogged As Boolean
End Class

''' <summary>Formatos en español para cantidades de comida.</summary>
Public NotInheritable Class FoodFormat

    Private Sub New()
    End Sub

    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Public Shared Function Kcal(value As Decimal) As String
        Return Math.Round(value).ToString("N0", Es)
    End Function

    Public Shared Function Grams(value As Decimal) As String
        Dim rounded = Math.Round(value, 1)
        Return If(rounded = Math.Floor(rounded), rounded.ToString("N0", Es), rounded.ToString("N1", Es)) & " g"
    End Function

    ''' <summary>Gramos de un macro: sin decimales a partir de 10 g.</summary>
    Public Shared Function Macro(value As Decimal) As String
        If value >= 10D Then Return Math.Round(value).ToString("N0", Es)
        Return Math.Round(value, 1).ToString("0.#", Es)
    End Function

End Class
