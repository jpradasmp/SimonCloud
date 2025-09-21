using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MongoDB.Driver;
using OCPPCore;

namespace OCPPSimonCore
{

    public class OCPPTransactionService : IOCPPTransactionService
    {

        private readonly IMongoDatabase _database;
        private readonly IMongoClient _client;

        public OCPPTransactionService(IMongoClient client, string databaseName)
        {
            _client = client;
            _database = _client.GetDatabase(databaseName); // Cambiar si es necesario
        }
        /// <summary>
    /// Recupera les transaccions per data
    /// </summary>
    /// <param name="startDate"></param>
    /// <param name="endDate"></param>
    /// <param name="boxId"></param>
    /// <returns></returns>
        public async Task<List<OCPPTransaction>> GetTransactionsAsync(DateTime startDate, DateTime endDate, string boxId, string Command)
        {
            var result = new List<OCPPTransaction>();
            var collections = await _database.ListCollectionNames().ToListAsync();

            if (collections.Contains(boxId))
            {
                var collection = _database.GetCollection<OCPPTransaction>(boxId);

                // Construcción del filtro
                var builder = Builders<OCPPTransaction>.Filter;
                FilterDefinition<OCPPTransaction> Filter;
              

                if (Command is not null)
                {
                    Enum.TryParse(typeof(IOCPPCommand.COMMANDS), Command, out var OCommand);
                    Filter = builder.And(builder.Gte(t => t.RequestTimestamp, startDate), builder.Lte(t => t.RequestTimestamp, endDate), builder.Eq(t => t.BoxId, boxId), builder.Eq(t => t.OCPPCommand, OCommand));
                }
                else
                {
                    Filter = builder.And(builder.Gte(t => t.RequestTimestamp, startDate), builder.Lte(t => t.RequestTimestamp, endDate), builder.Eq(t => t.BoxId, boxId));
                }

                var found = await collection.Find(Filter).ToListAsync();
                result.AddRange(found);
            }

            return result.OrderByDescending(x => x.RequestTimestamp).ToList();
        }
    }
}