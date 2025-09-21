# **Changelog**

### v2.0.0

##### Summary

* Servidor websocket con subprotocolo OCCPP 1.6. La URL debe estar formada por la dirección del host i la ruta "/ocpp/" por compatibilidad con el sistema actual.
Sólo acepta conexiones ws://

*   Implementa Gestión comandos OCPP Puntos a servidor 

    + Authorize
    + BootNotification
    + DiagnosticStatusNotification
    + FirmwareStatusNotification
    + HeartBeat
    + MeterValues
    + StartTransaction
    + Stop Transaction

*   Implementa Gestión comandos OCPP desde servidor a punto 
    
    + CancelReservation
    + ChangeConfiguration
    + ChangeAvailability
    + ClearChargingProfile
    + GetConfiguration    
    + GetDiagnostic
    + GetLocalListVersion
    + RemoteStart
    + RemoteStop
    + ReserveNow
    + SetChargingProfile
    + TriggerMessage
    + Unlock
    + Update Firmware

*   Logger en tiempo real de comandos enviados/recibidos por los puntos. El logger es accesible via URL. Se puede filtrar por punto y fijar un tiempo de refresco.
*   Publicación MQTT de métrica de actividad cuando el punto se desconecta del sistema.
*   Publicación MQTT de métrica de actividad de la instancia de la aplicación.



