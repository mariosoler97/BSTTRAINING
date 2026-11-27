Imports System.Configuration
Imports System.Data
Imports System.Data.SqlClient

''' <summary>Acceso centralizado a SQL Server. La cadena de conexión vive en Web.config.</summary>
Public NotInheritable Class Db

    Private Const ConnectionName As String = "ForjaDb"

    Public Shared ReadOnly Property ConnectionString As String
        Get
            Dim settings = ConfigurationManager.ConnectionStrings(ConnectionName)
            If settings Is Nothing OrElse String.IsNullOrWhiteSpace(settings.ConnectionString) Then
                Throw New ConfigurationErrorsException("Falta la cadena de conexión '" & ConnectionName & "' en Web.config.")
            End If
            Return settings.ConnectionString
        End Get
    End Property

    Public Shared Function OpenConnection() As SqlConnection
        Dim connection As New SqlConnection(ConnectionString)
        connection.Open()
        Return connection
    End Function

    Public Shared Function Param(name As String, value As Object) As SqlParameter
        Return New SqlParameter(name, If(value Is Nothing, CObj(DBNull.Value), value))
    End Function

    Public Shared Function Query(sql As String, ParamArray parameters As SqlParameter()) As DataTable
        Dim table As New DataTable()
        Using connection = OpenConnection()
            Using command As New SqlCommand(sql, connection)
                AddParameters(command, parameters)
                Using adapter As New SqlDataAdapter(command)
                    adapter.Fill(table)
                End Using
            End Using
        End Using
        Return table
    End Function

    Public Shared Function Execute(sql As String, ParamArray parameters As SqlParameter()) As Integer
        Using connection = OpenConnection()
            Using command As New SqlCommand(sql, connection)
                AddParameters(command, parameters)
                Return command.ExecuteNonQuery()
            End Using
        End Using
    End Function

    Public Shared Function Scalar(Of T)(sql As String, ParamArray parameters As SqlParameter()) As T
        Using connection = OpenConnection()
            Using command As New SqlCommand(sql, connection)
                AddParameters(command, parameters)
                Dim value = command.ExecuteScalar()
                If value Is Nothing OrElse Convert.IsDBNull(value) Then Return Nothing
                Return CType(Convert.ChangeType(value, GetType(T)), T)
            End Using
        End Using
    End Function

    Public Shared Sub AddParameters(command As SqlCommand, parameters As SqlParameter())
        If parameters Is Nothing Then Return
        For Each parameter In parameters
            If parameter IsNot Nothing Then command.Parameters.Add(parameter)
        Next
    End Sub

    Public Shared Function IntValue(row As DataRow, column As String, Optional fallback As Integer = 0) As Integer
        If row Is Nothing OrElse Not row.Table.Columns.Contains(column) Then Return fallback
        Dim raw = row(column)
        If raw Is Nothing OrElse Convert.IsDBNull(raw) Then Return fallback
        Try
            Return Convert.ToInt32(raw, Globalization.CultureInfo.InvariantCulture)
        Catch
            Return fallback
        End Try
    End Function

    Public Shared Function BoolValue(row As DataRow, column As String, Optional fallback As Boolean = False) As Boolean
        If row Is Nothing OrElse Not row.Table.Columns.Contains(column) Then Return fallback
        Dim raw = row(column)
        If raw Is Nothing OrElse Convert.IsDBNull(raw) Then Return fallback
        Try
            Return Convert.ToBoolean(raw, Globalization.CultureInfo.InvariantCulture)
        Catch
            Return fallback
        End Try
    End Function

    Public Shared Function DateValue(row As DataRow, column As String, Optional fallback As DateTime = Nothing) As DateTime
        If row Is Nothing OrElse Not row.Table.Columns.Contains(column) Then Return fallback
        Dim raw = row(column)
        If raw Is Nothing OrElse Convert.IsDBNull(raw) Then Return fallback
        Return Convert.ToDateTime(raw, Globalization.CultureInfo.InvariantCulture)
    End Function

    Public Shared Function NullableInt(row As DataRow, column As String) As Integer?
        If row Is Nothing OrElse Not row.Table.Columns.Contains(column) Then Return Nothing
        Dim raw = row(column)
        If raw Is Nothing OrElse Convert.IsDBNull(raw) Then Return Nothing
        Return Convert.ToInt32(raw, Globalization.CultureInfo.InvariantCulture)
    End Function

    Public Shared Function NullableDate(row As DataRow, column As String) As DateTime?
        If row Is Nothing OrElse Not row.Table.Columns.Contains(column) Then Return Nothing
        Dim raw = row(column)
        If raw Is Nothing OrElse Convert.IsDBNull(raw) Then Return Nothing
        Return Convert.ToDateTime(raw, Globalization.CultureInfo.InvariantCulture)
    End Function

    Public Shared Function StringValue(row As DataRow, column As String, Optional fallback As String = "") As String
        If row Is Nothing OrElse Not row.Table.Columns.Contains(column) Then Return fallback
        Dim raw = row(column)
        If raw Is Nothing OrElse Convert.IsDBNull(raw) Then Return fallback
        Return Convert.ToString(raw, Globalization.CultureInfo.InvariantCulture)
    End Function

End Class
