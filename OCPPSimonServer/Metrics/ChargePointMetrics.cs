using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace OCPPSimonServer.Metrics
{
    /// <summary>
    /// Metric is sent to the server on closing connection to manage statistic.
    /// </summary>
    public class ChargePointMetrics
    {
        public enum COMMUNICATION_STATE
        {
            Disconnected,
            Connected

        }

        /// <summary>
        /// Connected From
        /// </summary>
        public DateTime From { get; set; }
        /// <summary>
        /// Connected To
        /// </summary>
        public DateTime To { get; set; }

        /// <summary>
        /// Current Communication State
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public COMMUNICATION_STATE State { get; set; }

        public ChargePointMetrics(DateTime _From) {
            From = _From;
        }

    }
}
