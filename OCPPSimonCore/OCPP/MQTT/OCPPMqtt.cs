using System;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OCPPCore;

namespace OCPPSimonCore
{

    /// <summary>
/// Manages Serialize/Deserialize to/from mqtt broker
/// </summary>
    public class OCPPMqtt
    {

        public static string ToJson(IOCPPCommand Obj)
        {
            string OCPPJson = "";

            switch (Obj.Command)
            {
                case IOCPPCommand.COMMANDS.HEARTBEAT:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPHeartbeat)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.AUTHORIZE:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPAuthorize)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.START_TRANSACTION:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPStartTransaction)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.STOP_TRANSACTION:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPStopTransaction)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.BOOT_NOTIFICATION:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPBoot)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.DIAGNOSTIC_STATUS:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPDiagnosticsStatusNotification)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.FIRMWARE_STATUS:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPFirmwareStatusNotification)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.METER_VALUES:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPMeterValues)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.STATUS_NOTIFICATION:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPStatusNotification)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.CHANGE_AVAILABILITY:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPChangeAvailability)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.CHANGE_CONFIG:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPChangeConfiguration)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.REMOTE_START:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPRemoteStart)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.REMOTE_STOP:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPRemoteStop)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.RESET:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPReset)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.UNLOCK:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPUnlock)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.TRIGGER_MESSAGE:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPTriggerMessage)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.RESERVE_NOW:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPReserveNow)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.GET_CONFIGURATION:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPGetConfiguration)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.CANCEL_RESERVATION:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPCancelReservation)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.SET_CHARGING_PROFILE:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPSetChargingProfile)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.CLEAR_CHARGING_PROFILE:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPClearChargingProfile)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.SEND_LOCAL_LIST:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPSendLocalList)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.GET_LOCAL_LIST_VERSION:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPGetLocalListVersion)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.GET_DIAGNOSTICS:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPGetDiagnostics)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.UPDATE_FIRMWARE:
                    {
                        OCPPJson = JsonConvert.SerializeObject((CPUpdateFirmware)Obj);
                        break;
                    }
                case IOCPPCommand.COMMANDS.CLEAR_CACHE:
                    {
                        break;
                    }
                case IOCPPCommand.COMMANDS.GET_COMPOSITE_SCHEDULE:
                    {
                        break;
                    }
                case IOCPPCommand.COMMANDS.DATA_TRANSFER:
                    {
                        break;
                    }
            }

            return OCPPJson;
        }

        public static IOCPPCommand FromJson(string Obj)
        {
           
            var jsonObject = JObject.Parse(Obj);
            IOCPPCommand OCPPObject = null;
            try
            {


                if (Enum.TryParse(jsonObject["Command"]?.ToString(), out IOCPPCommand.COMMANDS Command))
                {
                    switch (Command)
                    {
                        case IOCPPCommand.COMMANDS.HEARTBEAT:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPHeartbeat));
                                break;
                            }                     
                        case IOCPPCommand.COMMANDS.AUTHORIZE:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPAuthorize));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.START_TRANSACTION:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPStartTransaction));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.STOP_TRANSACTION:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPStopTransaction));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.BOOT_NOTIFICATION:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPBoot));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.DIAGNOSTIC_STATUS:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPDiagnosticsStatusNotification));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.FIRMWARE_STATUS:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPFirmwareStatusNotification));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.METER_VALUES:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPMeterValues));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.STATUS_NOTIFICATION:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPStatusNotification));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.CHANGE_AVAILABILITY:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPChangeAvailability));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.CHANGE_CONFIG:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPChangeConfiguration));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.REMOTE_START:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPRemoteStart));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.REMOTE_STOP:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPRemoteStop));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.RESET:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPReset));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.UNLOCK:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPUnlock));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.TRIGGER_MESSAGE:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPTriggerMessage));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.RESERVE_NOW:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPReserveNow));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.GET_CONFIGURATION:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPGetConfiguration));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.CANCEL_RESERVATION:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPCancelReservation));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.SET_CHARGING_PROFILE:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPSetChargingProfile));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.CLEAR_CHARGING_PROFILE:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPClearChargingProfile));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.SEND_LOCAL_LIST:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPSendLocalList));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.GET_LOCAL_LIST_VERSION:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPGetLocalListVersion));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.GET_DIAGNOSTICS:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPGetDiagnostics));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.UPDATE_FIRMWARE:
                            {
                                OCPPObject = (IOCPPCommand)JsonConvert.DeserializeObject(Obj, typeof(CPUpdateFirmware));
                                break;
                            }
                        case IOCPPCommand.COMMANDS.CLEAR_CACHE:
                            {
                                break;
                            }
                        case IOCPPCommand.COMMANDS.GET_COMPOSITE_SCHEDULE:
                            {
                                break;
                            }
                        case IOCPPCommand.COMMANDS.DATA_TRANSFER:
                            {
                                break;
                            }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                OCPPObject = null;
            }
            return OCPPObject;

        }

    }
}