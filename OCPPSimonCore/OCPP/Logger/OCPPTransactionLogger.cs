using System;
using System.Threading.Tasks;
using MongoDB.Bson;
using MongoDB.Driver;
using OCPPCore;

namespace OCPPSimonCore
{

    public class OCPPTransactionLogger
    {
        private readonly IMongoClient _client;
        private readonly IMongoDatabase _database;
        private readonly int _PersistenceDays;

        public OCPPTransactionLogger(IMongoClient client, string databaseName, int PersistenceDays)
        {
            _client = client;
            _database = _client.GetDatabase(databaseName);
            _PersistenceDays = PersistenceDays;
        }
        /// <summary>
    /// Crea la transacció
    /// </summary>
    /// <param name="boxId"></param>
    /// <param name="requestContent"></param>
    /// <returns></returns>
        public async Task<string> CreateRequestAsync(string boxId, IOCPPCommand.COMMANDS OCPPCmd, string requestContent)
        {
            string collectionName = boxId;
            await EnsureCollectionExistsAsync(collectionName);

            var collection = _database.GetCollection<OCPPTransaction>(collectionName);

            var transaction = new OCPPTransaction()
            {
                BoxId = boxId,
                RequestTimestamp = DateTime.UtcNow,
                Request = requestContent,
                Response = null,
                AnswerTimestamp = DateTime.MinValue,
                Status = OCPPTransaction.STATES.PENDING,
                OCPPCommand = OCPPCmd
            };

            await collection.InsertOneAsync(transaction);
            return transaction.Id;
        }
        /// <summary>
    /// Actualitza la trransacció
    /// </summary>
    /// <param name="boxId"></param>
    /// <param name="transactionId"></param>
    /// <param name="responseContent"></param>
    /// <returns></returns>
        public async Task UpdateResponseAsync(string boxId, string transactionId, string responseContent)
        {
            var collection = _database.GetCollection<OCPPTransaction>(boxId);
            var filter = Builders<OCPPTransaction>.Filter.Eq(x => x.Id, transactionId);

            var update = Builders<OCPPTransaction>.Update.Set(x => x.Response, responseContent).Set(x => x.AnswerTimestamp, DateTime.UtcNow).Set(x => x.Status, OCPPTransaction.STATES.COMPLETED);



            await collection.UpdateOneAsync(filter, update);
        }
        /// <summary>
    /// Marca la transacció com a Timeout
    /// </summary>
    /// <param name="boxId"></param>
    /// <param name="transactionId"></param>
    /// <returns></returns>
        public async Task MarkAsTimeoutAsync(string boxId, string transactionId)
        {
            var collection = _database.GetCollection<OCPPTransaction>(boxId);
            var filter = Builders<OCPPTransaction>.Filter.Eq(x => x.Id, transactionId);

            var update = Builders<OCPPTransaction>.Update.Set(x => x.Status, OCPPTransaction.STATES.TIMEOUT).Set(x => x.AnswerTimestamp, DateTime.UtcNow);


            await collection.UpdateOneAsync(filter, update);
        }
        /// <summary>
    /// Comprova si existeix la col·lecció
    /// </summary>
    /// <param name="collectionName"></param>
    /// <returns></returns>
        private async Task EnsureCollectionExistsAsync(string collectionName)
        {
            var filter = new BsonDocument("name", collectionName);
            var options = new ListCollectionNamesOptions() { Filter = filter };
            var collections = await _database.ListCollectionNamesAsync(options);

            if (!await collections.AnyAsync())
            {
                await _database.CreateCollectionAsync(collectionName);
                await EnsureTTLIndexAsync(collectionName);
            }
        }

        /// <summary>
    /// Crea un controlador per eliminar les dades antigues. Directament executat per Mongo.
    /// </summary>
    /// <param name="boxId"></param>
    /// <returns></returns>
        public async Task EnsureTTLIndexAsync(string boxId)
        {
            var collection = _database.GetCollection<OCPPTransaction>(boxId);

            var indexOptions = new CreateIndexOptions() { ExpireAfter = TimeSpan.FromDays(_PersistenceDays) };

            var indexKeys = Builders<OCPPTransaction>.IndexKeys.Ascending(t => t.RequestTimestamp);

            var indexModel = new CreateIndexModel<OCPPTransaction>(indexKeys, indexOptions);

            await collection.Indexes.CreateOneAsync(indexModel);
        }


    }
}