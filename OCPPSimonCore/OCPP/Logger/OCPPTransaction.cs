using System;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using OCPPCore;

namespace OCPPSimonCore
{

    public class OCPPTransaction
    {

        public enum STATES
        {
            PENDING,
            COMPLETED,
            TIMEOUT,
            FAILED
        }


        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        /// <summary>
    /// The Chargepoint BoxId
    /// </summary>
    /// <returns></returns>
        public string BoxId { get; set; }

        /// <summary>
    /// Request Timestamp
    /// </summary>
    /// <returns></returns>
        public DateTime RequestTimestamp { get; set; }

        /// <summary>
    /// Answer Timestamp
    /// </summary>
    /// <returns></returns>
        public DateTime AnswerTimestamp { get; set; }
        /// <summary>
    /// Request Content
    /// </summary>
    /// <returns></returns>
        public string Request { get; set; }
        /// <summary>
    /// Answer Content
    /// </summary>
    /// <returns></returns>
        public string Response { get; set; }
        /// <summary>
    /// Status of the transaction: Pending, Completed, Timeout, Failed
    /// </summary>
    /// <returns></returns>
        [BsonRepresentation(BsonType.String)]
        public STATES Status { get; set; }
        /// <summary>
    /// Tipo de Comando
    /// </summary>
    /// <returns></returns>
        [BsonRepresentation(BsonType.String)]
        public IOCPPCommand.COMMANDS OCPPCommand { get; set; }
    }
}