using OCPPCore;

namespace OCPPSimonCore
{
    public class OCPPWebsocketMessage
    {
        /// <summary>
    /// The whole message
    /// </summary>
    /// <returns></returns>
        public string Message { get; set; }

        /// <summary>
    /// OCPP Command Id
    /// </summary>
    /// <returns></returns>
        public string OCPPCommandId { get; set; }

        /// <summary>
    /// OCPP Command Kind
    /// </summary>
    /// <returns></returns>
        public string OCPPCommandText { get; set; }

        /// <summary>
    /// Json Content
    /// </summary>
    /// <returns></returns>
        public string Json { get; set; }

        /// <summary>
    /// Enumeration command
    /// </summary>
    /// <returns></returns>
        public IOCPPCommand.COMMANDS OCPPCommand { get; set; }

        /// <summary>
        /// The Protocol State (Request / Response)
        /// </summary>
        /// <returns></returns>
        public IOCPPCommand.OCPP_PROTOCOL_STATE ProtocolState { get; set; }

        /// <summary>
        /// Error Code
        /// </summary>
        public IOCPPCommand.OCPP_ERRORS OCPPErrorCode;
        /// <summary>
        /// Error description
        /// </summary>
        public string OCPPErrorDescription;

    }
}