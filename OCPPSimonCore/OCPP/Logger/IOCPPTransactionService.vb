Public Interface IOCPPTransactionService
    Function GetTransactionsAsync(startDate As DateTime, endDate As DateTime, boxId As String, Command As String) As Task(Of List(Of OCPPTransaction))
End Interface
