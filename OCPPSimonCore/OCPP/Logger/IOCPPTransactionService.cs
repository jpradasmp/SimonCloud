using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OCPPSimonCore
{
    public interface IOCPPTransactionService
    {
        Task<List<OCPPTransaction>> GetTransactionsAsync(DateTime startDate, DateTime endDate, string boxId, string Command);
    }
}