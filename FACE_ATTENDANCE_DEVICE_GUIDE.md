# Face Attendance Device and MQTT Broker Guide

This guide describes the device-registration, MQTT connection, and remote device-command flows in this repository. It distinguishes implemented behavior from the operational workflow supplied separately.

## 1. Register a device and create its MQTT account

Before registration, set the device's MQTT/registration address field to the API server's reachable address, for example `http://<API_IP>:<API_PORT>/api`. This is the registration API address, not the MQTT broker host and port. In this repository, the registration route is `POST /api/auth/validate`; configure the full URL if the device requires it, or confirm that its firmware appends `/auth/validate` to the `/api` base address.

The device firmware should submit the registration data automatically when it contacts this address. The API expects `deviceId`, `time`, and `product_key` in the request body and a `sign` header. The field is named `product_key` in this API (not `product_id`).

The device-registration endpoint is `POST /api/auth/validate`. It expects a JSON body containing:

```json
{
  "deviceId": "DEVICE_ID",
  "time": 0,
  "product_key": "PRODUCT_KEY"
}
```

The request must also include a `sign` header. The timestamp is a Unix timestamp in seconds and must be within five minutes of the server's current time. The device ID must not contain MQTT topic separators or wildcards (`/`, `+`, `#`).

After validating the request, the API creates an MQTT user if one does not already exist:

- **Username:** configured `ClientKey` followed by the device ID.
- **Password:** configured `MqttPassword`.
- **Role:** configured device role, created during admin bootstrap if needed.
- **Hierarchy:** bootstrap admin user, for newly created device accounts.

The password is stored as a hash. The response includes MQTT connection settings and topic prefixes: `client_key`, `username`, `password`, `server_client_id`, `port`, `IP`, `host`, `token`, `order_topic`, `info_topic`, `result_server_topic`, and `result_device_topic`.

### Important differences from the supplied workflow

- The code does not generate a unique random password for each device. Devices use the configured `MqttPassword`.
- Device registration does not check school/company assignment, queue devices for approval, or assign a device to a school. Newly created device accounts are placed under the bootstrap admin.
- If the generated username already exists, the existing account is reused. Its hierarchy is not automatically reassigned.
- The `connectadmin.replsolutions.com` server-account workflow described in the operational notes is external to this repository.

## 2. Connect a device to the broker

1. Configure the device's network connection and point it at the broker host/IP and port returned by registration.
2. Connect using the returned MQTT username and password. Use the broker's configured TLS or non-TLS endpoint as applicable.
3. Use the registered device identity and returned topic prefixes to publish and subscribe. The API's device commands use topics under the device's hierarchy, including `order/<token>/<deviceId>`, `server/result/<token>/<deviceId>`, and `info/<token>/<deviceId>`.
4. The broker checks the username and password against the user database, then applies publish/subscribe authorization using the user's hierarchy and role ACLs.
5. Confirm the connection through `GET /api/clients` or inspect a specific connection with `GET /api/clients/{clientId}`.

The broker port defaults to `1883` if no other port is specified. Configure production values in the deployment settings; do not rely on sample settings as production values.

## 3. Complete working flow

1. Configure the broker, database, bootstrap admin, device-registration settings, and device role.
2. Configure the device with network access and the broker's registration address.
3. Have the device submit its signed registration request to `POST /api/auth/validate`.
4. The API validates the request, creates or reuses the device MQTT user, and returns credentials and topic prefixes.
5. The device connects to MQTT using those credentials.
6. Confirm the connection in `GET /api/clients` or `GET /api/clients/{clientId}`.
7. Admin users can issue supported device commands through the authenticated `api/clients` endpoints:
   - Reboot: `POST /api/clients/{clientId}/reboot`
   - Factory reset/recovery: `POST /api/clients/{clientId}/recover`
   - Get logs: `GET /api/clients/{clientId}/log`
   - Firmware update: `POST /api/clients/{clientId}/firmware`
   - Get parameters: `GET /api/clients/{clientId}/parameters`
   - Set parameters: `POST /api/clients/{clientId}/parameters`
   - Check lock status: `GET /api/clients/{clientId}/lock-status`
   - Lock: `POST /api/clients/{clientId}/lock`
   - Unlock: `POST /api/clients/{clientId}/unlock`
8. Configure employee/time-period attendance data and verification behavior using the device or a separate attendance-management system. This repository does not implement general employee or time-period CRUD APIs.

## 4. Configure the Face Attendance Device

### Device setup

The supplied operational notes recommend:

1. Connect the device to Wi-Fi or Ethernet.
2. Disable the device web server if required by the deployment.
3. Enter the correct broker address and port.
4. Register the device and apply the MQTT settings returned by the registration endpoint.
5. Confirm that it connects before attempting remote commands.

The local network and web-server settings are device-side configuration; this repository does not expose APIs for changing them.

### Attendance setup

The supplied operational notes recommend:

1. Add the required time-period access.
2. Add employees.
3. Select the permitted verification method, such as face-only or face-or-card.

The repository does not implement dedicated APIs for adding, updating, deleting, or listing employees or time-period access. It also does not implement remote-entry send/cancel operations.

### Remote admin employee and parameters

The repository supports a limited employee operation for locking/unlocking a device:

- `POST /api/clients/{clientId}/lock` adds a configured admin employee to the device.
- `POST /api/clients/{clientId}/unlock` removes that employee.
- `GET /api/clients/{clientId}/lock-status` checks its status.

Employee details and image settings are read from the `DeviceEmployee` configuration. The configured image must be available to the device at the public URL used by the API.

The API also exposes generic device-parameter get/set commands. It does not define specific fields or supported values for verification modes, so whether those modes can be changed through generic parameters depends on the device firmware.

### Workflow gaps

- Registration does not automatically lock the device; locking is a separate admin command.
- There is no explicit server-update MQTT/IP command or device-registration approval queue in the repository.
- The supplied note ends with “Things that should be responded to device automatically” but does not list the expected responses.

## Implementation references

- Registration and login: [AuthController.cs](src/REPL.Api/Auth/AuthController.cs)
- User account management: [UsersController.cs](src/REPL.Api/Users/UsersController.cs)
- Device commands: [ClientsController.cs](src/REPL.Api/ClientsController/ClientsController.cs) and [DeviceCommandService.cs](src/REPL.Api/Services/DeviceCommandService.cs)
- MQTT authentication and authorization: [AuthenticationService.cs](src/REPL.MqttBroker/Services/AuthenticationService.cs) and [ACLService.cs](src/REPL.MqttBroker/Services/ACLService.cs)
- MQTT settings: [MqttBrokerOptions.cs](src/REPL.MqttBroker/Options/MqttBrokerOptions.cs) and [appsettings.json](src/REPL.Api/appsettings.json)
- Device employee configuration: [DeviceEmployeeOptions.cs](src/REPL.Api/Services/DeviceEmployeeOptions.cs)
