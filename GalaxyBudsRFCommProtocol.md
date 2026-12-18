## Galaxy Buds RFComm Protocol Notes

[TOC]

## Packets

### General notes

FrameType: if `payload size > 250` then `1` else `0`

ExtendedFrameType: if `payload size > 250` then `2` else `1` (byte)

### Non-fragmented

| Name                                               | Value (hex) | Size                  |
| -------------------------------------------------- | ----------- | --------------------- |
| Preamble                                           | FE          | 1 byte                |
| Type (Req = 0 or Rsp = 1)<sup>[1]</sup>            | 0x          | 1 byte                |
| Payload size                                       | xx          | 1 byte                |
| Message ID                                         | xx          | 1 byte                |
| Message payload                                    | ...         | dynamic<sup>[2]</sup> |
| Checksum<sup>[3]</sup> (CRC16-CCITT)<sup>[4]</sup> | xx xx       | 2 byte                |
| Postamble                                          | EE          | 1 byte                |
> <sup>[1] </sup>maybe more types -> used by isFragment()
>
> <sup>[2]</sup> calculation: `x = payload size - 1 byte (msg_id) - 2 bytes (crc)` 
>
> <sup>[3]</sup> checksum of the Message ID and content
>
> <sup>[4]</sup> more details: <https://gist.github.com/ThePBone/435b625418945592d7a0a3f04adc67b0>

### Fragmented

Skipped for now; only used for large data transmissions (e.g. Firmware OTA, Core Dumps)

## Messages

### SPP names in developer tools

The same ID can have different names across models. For example, `0xB2` is `SET_HA_NS` on Buds3, `SET_HA_GAIN` on Buds3 FE and `HA_GAIN` on Buds4. A name alone does not indicate that the device handles the message.

The [firmware lookup](GalaxyBudsClient/Interface/Developer/FirmwareSppMessageNames.cs) uses one reference build per model, regardless of the connected firmware version. The builds below come from the [firmware archive](https://github.com/timschneeb/galaxy-buds-firmware-archive/tree/d9c720d3d258071a37366bde8358e8ed01027bb0) and Samsung FOTA for SM-U600. Where no TWU name table was found, [the client](GalaxyBudsClient/Interface/Developer/DeveloperMessageIds.cs) uses labels verified in the corresponding Samsung Android manager. Other IDs keep their client names.

| Model | Reference build | Name source |
| --- | --- | --- |
| Buds | R170XXU0ATG1 | Android manager 2.1.26031351 |
| Buds+ | R175XXU0AUK1 | Android manager 6.0.26031351 |
| Buds Live | R180XXU0AVJ1 | Android manager 6.0.26031351 |
| Buds Pro | R190XXU0AVF1 | Android manager 6.0.26031351 |
| Buds2 | R177XXU0AYF1 | TWU |
| Buds2 Pro | R510XXU0AZK1 | TWU |
| Buds FE | R400NXXU0AYF1 | TWU |
| Buds Core | R410XXU0AYI2 | Android manager 8.5.26070351 |
| Buds3 | R530XXU0AZK1 | TWU |
| Buds3 Pro | R630XXU0AZG2 | TWU |
| Buds3 FE | R420XXU0AZC1 | TWU |
| Buds4 | R540XXU0AZK2 | TWU |
| Buds4 Pro | R640XXU0AZD2 | TWU |
| Buds On | U600XXU0AZK4 | TWU |

### Send

#### MSG_ID_UPDATE_TIME

| Index | Name      | Description                                              | Size   |
| ----- | --------- | -------------------------------------------------------- | ------ |
| 0     | Timestamp | Milliseconds since 1970 as long byte buffer              | 8 byte |
| 8     | Timezone  | Timezone offset (amount of ms to add) as int byte buffer | 4 byte |

#### MSG_ID_MANAGER_INFO

| Index | Name            | Description                    | Size   |
| ----- | --------------- | ------------------------------ | ------ |
| 0     | *Hardcoded*     | Always contains 1              | 1 byte |
| 1     | IsSamsungDevice | Samsung device = 1, Other = 2  | 1 byte |
| 2     | AndroidSdk      | Android Version as SDK Integer | 1 byte |

Might be used to enable phone-exclusive functions

#### MSG_ID_VOICE_NOTI_STATUS

| Index | Name   | Description | Size   |
| ----- | ------ | ----------- | ------ |
| 0     | Status | 0 or 1      | 1 byte |

Used to prepare for client-based TTS voice notifications. Does not seem to have any effect

#### MSG_ID_NOTIFICATION_INFO

| Index | Name | Description                                          | Size   |
| ----- | ---- | ---------------------------------------------------- | ------ |
| 0     | ?    | 0 or 1; Probably used to play an internal beep sound | 1 byte |

Used for notifications. Does not seem to have any effect

#### MSG_ID_GAME_MODE

| Index | Name  | Description                                             | Size   |
| ----- | ----- | ------------------------------------------------------- | ------ |
| 0     | Mode? | Set to 2 if phone supports Game Mode, otherwise unknown | 1 byte |

Unknown effect. Only used on Samsung devices with Game Mode available.

#### MSG_ID_EQUALIZER

| Index | Name    | Description       | Size   |
| ----- | ------- | ----------------- | ------ |
| 0     | Enabled | 0 or 1; Enable EQ | 1 byte |
| 1     | Preset  | 0-10; Preset      | 1 byte |

##### Presets

| Preset ID | Description                        |
| --------- | ---------------------------------- |
| 0         | Bass boost (optimized for Dolby)   |
| 1         | Soft (optimized for Dolby)         |
| 2         | Dynamic (optimized for Dolby)      |
| 3         | Clear (optimized for Dolby)        |
| 4         | Treble boost (optimized for Dolby) |
| 5         | Bass boost                         |
| 6         | Soft                               |
| 7         | Dynamic                            |
| 8         | Clear                              |
| 9         | Treble boost                       |

#### MSG_ID_LOCK_TOUCHPAD

| Index | Name    | Description           | Size   |
| ----- | ------- | --------------------- | ------ |
| 0     | Enabled | 0 or 1; Touchpad lock | 1 byte |

##### Galaxy Buds4 and Buds4 Pro touch controls

R540XXU0AZK2 and R640XXU0AZD2 accept a 10-byte `0x90` request. The fields are master, single tap, double tap, triple tap, hold, double tap during calls, hold during calls, swipe, quick launch and an unused byte. The app sets master and the last two bytes to `1`. The firmware forces hold on in its reply.

#### MSG_ID_SET_AMBIENT_MODE

| Index | Name    | Description                  | Size   |
| ----- | ------- | ---------------------------- | ------ |
| 0     | Enabled | 0 or 1; Enable ambient sound | 1 byte |

#### MSG_ID_AMBIENT_VOICE_FOCUS

| Index | Name | Description                   | Size   |
| ----- | ---- | ----------------------------- | ------ |
| 0     | Type | 0 or 1; Default or VoiceFocus | 1 byte |

#### MSG_ID_AMBIENT_VOLUME

| Index | Name   | Description         | Size   |
| ----- | ------ | ------------------- | ------ |
| 0     | Volume | 1-5; Ambient volume | 1 byte |

#### MSG_ID_MUTE_EARBUD

| Index | Name            | Description  | Size   |
| ----- | --------------- | ------------ | ------ |
| 0     | LeftMuteStatus  | 0 or 1; Mute | 1 byte |
| 1     | RightMuteStatus | 0 or 1; Mute | 1 byte |

Only available in FindMyGear mode

#### MSG_ID_SET_TOUCHPAD_OPTION

| Index | Name        | Description                               | Size   |
| ----- | ----------- | ----------------------------------------- | ------ |
| 0     | LeftOption  | ID of Action to be set on the left device | 1 byte |
| 1     | RightOption | ID of Action to be set on the left device                                          | 1 byte |

##### Available Actions

| ID   | Description                                          |
| ---- | ---------------------------------------------------- |
| 0    | Voice assistant                                      |
| 1    | Quick ambient sound                                  |
| 2    | Volume (if set on left: volume down, else volume up) |
| 3    | Ambient sound                                        |
| 4    | Spotify SpotOn (requires client compatibility)       |
| 5    | Other... (left only)                                 |
| 6    | Other... (right only)                                |

#### MSG_ID_MAIN_CHANGE

| Index | Name   | Description                                     | Size   |
| ----- | ------ | ----------------------------------------------- | ------ |
| 0     | Device | Hand-over main connection (1 = left, 0 = right) | 1 byte |

#### Parameter-less messages

| Message ID                   | Description                                                  |
| ---------------------------- | ------------------------------------------------------------ |
| MSG_ID_FIND_MY_EARBUDS_START | Starts playing loud beeping sounds                           |
| MSG_ID_FIND_MY_EARBUDS_STOP  | Stops playing and return to the default BT audio             |
| MSG_ID_DEBUG_SERIAL_NUMBER   | Returns serial number for both devices                       |
| MSG_ID_RESET                 | Resets device to factory defaults and responds with a result code |
| MSG_ID_DEBUG_GET_ALL_DATA    | Returns version data and sensor measurements                 |
| MSG_ID_DEBUG_BUILD_INFO      | Returns device string for both devices                       |
| MSG_ID_LOG_SESSION_OPEN      | Open logging session and disconnect the music stream         |
| MSG_ID_LOG_SESSION_CLOSE     | Close logging session and resume the music stream            |
| MSG_ID_BATTERY_TYPE      | Returns battery type strings for both devices                |

### Receive

#### MSG_ID_EXTENDED_STATUS_UPDATED

| Index | Name                   | Description                                               | Size   |
| ----- | ---------------------- | --------------------------------------------------------- | ------ |
| 0     | VersionOfMR            | 1 or 2; Also used to check for the new ambient module     | 1 byte |
| 1     | EarType                | 0 or 1; Unused<sup>[1] </sup>                             | 1 byte |
| 2     | DeviceBatGageL         | 0-100%; Battery (L)                                       | 1 byte |
| 3     | DeviceBatGageR         | 0-100%; Battery (R)                                       | 1 byte |
| 4     | TwsStatus              | 0 or 1; Coupled device status<sup>[1] </sup>              | 1 byte |
| 5     | MainConnection         | 0 (R) or 1 (L); Current main connection<sup>[1] </sup>    | 1 byte |
| 6     | WearingStatus          | 0 (none), 1 (L), 16 (R), 17 (both)<sup>[1] </sup>         | 1 byte |
| 7     | AmbientSoundEnable     | 0 or 1; Is ambient sound enabled<sup>[1] </sup>           | 1 byte |
| 8     | AmbientSoundType       | 0 or 1; Is voice focus mode enabled<sup>[1] </sup>        | 1 byte |
| 9     | AmbientSoundVolume     | Ambient sound volume<sup>[2] </sup>                       | 1 byte |
| 10    | EqualizerEnable        | 0 or 1; Is EQ enabled<sup>[1] </sup>                      | 1 byte |
| 11    | EqualizerType          | 0-10<sup>[3]</sup>; EQ type                               | 1 byte |
| 12    | \<dynamic\>            | Touch lock state (+ one option slot, if byte 13 not used) | 1 byte |
| 13    | \<dynamic\> (optional) | Touch option (L and R)<sup>[4]</sup>                      | 1 byte |

> <sup>[1] </sup>additional code: -1 (test code)
>
> <sup>[2] </sup>post-calculation: `int saved = vol + -1;` -> expected range [1;5]
>
> <sup>[3] </sup>range: [0;10] -> `if (type >= 5) type -= 5;` -> actual range: [0;5]
>
> <sup>[4]</sup>byte 13 is only required for touch actions that can set two different actions for L and R long press at the same time. If only one option slot is sufficent, byte 13 is not transmitted and the single action is stored in byte 12 alongside the touch lock state which can be either 0 or 1.

The device probably expects a response. The same SPPMessage should be sent back (response type) and after that, you should transmit basic (android) manager app information. (Refer to [`MSG_ID_MANAGER_INFO`](#MSG_ID_MANAGER_INFO))

##### Byte 12 and 13

**Single touch option**

* Byte 13 is not transmitted, instead the option is stored inside byte 12
* Used by 'volume button preset'

```java
byte lock_touchpad_status = (sppMessage.getParameters()[12] & 240) >> 4;
byte touchpad_option = sppMessage.getParameters()[12] & 15;
storeLeftTouchpadOption(touchpad_option);
```

**Double touch option**

* Byte 13 is transmitted, both options are stored inside
* The touch lock state remains in byte 12

```java
byte lock_touchpad_status = sppMessage.getParameters()[12] & 255;
byte touchpad_option_l = (sppMessage.getParameters()[13] & 240) >> 4;
byte touchpad_option_r = sppMessage.getParameters()[13] & 15;
```

_____

#### MSG_ID_STATUS_UPDATED

| Index | Name           | Description                                            | Size   |
| ----- | -------------- | ------------------------------------------------------ | ------ |
| 0     | EarType        | 0 or 1; Unused<sup>[1] </sup>                          | 1 byte |
| 1     | DeviceBatGageL | 0-100%; Battery (L)                                    | 1 byte |
| 2     | DeviceBatGageR | 0-100%; Battery (R)                                    | 1 byte |
| 3     | TwsStatus      | 0 or 1; Coupled device status<sup>[1] </sup>           | 1 byte |
| 4     | MainConnection | 0 (R) or 1 (L); Current main connection<sup>[1] </sup> | 1 byte |
| 5     | WearingStatus  | 0 (none), 1 (L), 16 (R), 17 (both)<sup>[1] </sup>      | 1 byte |


> <sup>[1] </sup>additional code: -1 (test code)

The device probably expects a response. The same SPPMessage should be sent back (response type) and after that, you should transmit basic (android) manager app information. (Refer to [`MSG_ID_MANAGER_INFO`](#MSG_ID_MANAGER_INFO))

#### MSG_ID_RESP

| Index | Name             | Description                                               | Size   |
| ----- | ---------------- | --------------------------------------------------------- | ------ |
| 0     | Action           | Original ID of message sent to the earbuds                | 1 byte |
| 1     | ResultCode       | Result/error code (0 = Success)                           | 1 byte |
| 2     | ExtraData (opt.) | Only used if the MainConnection has been manually changed | 2 byte |

Generic response. Android app always sends a time update if received.

##### Exceptions

[UNCHECKED] If byte 0 corresponds to 112, then we're looking at the response message of a manual MainConnection change. In this case, byte 2 describes which earpiece is declared as the main connection 0 (R) or 1 (L).

## Galaxy Buds4 Pro controls

These SPP payloads apply to R640XXU0AZD2. All offsets below count from zero within the extended status payload, excluding the message ID. Each request field occupies one byte.

| SPP ID | Request fields in wire order | Extended status |
| --- | --- | --- |
| `0x49` Loud sound reduction | Response level, enabled, `0` | Preserve the level from [61]. The switch is at [60]. |
| `0x64` Voice commands | `1`, enabled | [47] is the switch. [48] identifies the installed language. |
| `0x82` Custom ambient sound | Enabled, left, right, beamforming, front voice boost, background noise reduction | [29], high and low nibbles of [30], [36], [40], [37] |
| `0x83` ANC strength | Level from 0 to 4 | [24] holds the level. The UI displays 1 to 5. |

For `0x82`, preserve every field the user did not change. Each ear has a volume range of 0 to 4. Front voice boost is active when [40] equals 1 and the background noise reduction range is 0 to 14. The firmware fixes the tone at 2 and omits it from this request. R540XXU0AZK2 acknowledges this command without applying the settings.

## Galaxy Buds On (SM-U600)

U600XXU0AZK4 uses the shared SPP service `2e73a4ad-332d-41fc-90e2-16bef06523f2`. The device ID is the final two bytes of `d908aab5-7a90-4cbe-8641-86a553dbXXXX` in big-endian order. The U600 IDs are `016B`, `016C` and `016D`.

The revision 1 extended status (`0x61`) has 63 payload bytes. Byte [1] is ear type 15. Charging flags are in [43] and use the same bits as [7] in short status (`0x60`). Bytes [60] and [61] are gesture settings. The last byte [62] reports automatic left/right detection.

| SPP ID | Desktop request payload | Extended status |
| --- | --- | --- |
| `0x1B` Automatic left/right detection | Enabled | [62]. Event `0x1A` subtype 5 also reports the setting in [1]. |
| `0x64` Voice commands | `1`, enabled | [47] enabled, [48] language, [54–56] version |
| `0x6C` Auto pause and resume | Enabled | [46] |
| `0x86` Equalizer | Flat `0`, presets `1–5`, custom `6` | [9] |
| `0x89` Custom equalizer | `9`, then nine signed gains | Select mode `6` with `0x86`. |
| `0x90` Tap controls | `1`, single, double, triple, `1`, double during calls, hold during calls | [10] bits 7, 3, 2, 1, 0, 4, 5 |
| `0x92` Hold for volume | `6, 6` on or `0, 0` off | [11] high nibble left, low nibble right |

The desktop requests above use the short layouts accepted by the firmware. Android also sends extended forms of `0x90` and `0x92`. The build string occupies bytes [2–21] of `DEBUG_GET_ALL_DATA` (`0x26`).

## Other notes

* (Extended) Status Update requires (?) RESP with result code
