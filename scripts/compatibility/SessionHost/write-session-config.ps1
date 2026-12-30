param(
    [Parameter(Mandatory)][string]$OutputPath,
    [string]$ZoneName = 'Rogue Trader local native check',
    [int]$Port = 21337,
    [int]$MaxPlayers = 1,
    [int]$ConnectionTimeoutMs = 10000
)
$ErrorActionPreference = 'Stop'
# Shared NEW/provisional diagnostic config; canonical Rogue CFG/data unchanged.
@"
<xml>
  <server>
    <zoneConfig value="rogue.cfg" /><zoneName value="$ZoneName" />
    <zoneDescription value="Bounded original-content local native session; standalone no persistence" />
    <zoneIsAdvanced value="false" /><bindIP value="127.0.0.1" /><bindPort value="$Port" />
    <maxPlayers value="$MaxPlayers" /><gameType value="" /><loadBlobs value="true" />
    <updateGlobalNws value="" /><copyServerFrom value="" />
    <pathFindingEnabled value="false" /><pathFindingEnabledNew value="false" />
    <ipAllowlistFile value="loopback-allowlist.txt" /><logPackets value="false" />
  </server>
  <database><connectionDelay value="0" /></database><assets><location value="assets" /></assets>
  <protocol><udpMaxSize value="512" /><crcLength value="2" /><connectionTimeout value="$ConnectionTimeoutMs" />
    <clientPingFreq value="1000" /><logUnknownPackets value="false" /></protocol>
  <arena><maxArenaItems value="512" /><maxArenaVehicles value="512" /><allowArenaCreation value="false" />
    <gameCheckInterval value="1000" />
    <!-- NEW/provisional diagnostic routing only; original Rogue CFG and gameplay values remain unchanged. -->
    <routing><routeRange value="1000" /><routeWeaponRange value="1000" />
      <routeRadarRange value="2000" /><routeRadarRangeFactor value="2" />
      <routeRadarRangeFar value="4000" /><routeRadarRangeFarFactor value="4" /></routing></arena>
</xml>
"@ | Set-Content -LiteralPath $OutputPath -Encoding utf8
