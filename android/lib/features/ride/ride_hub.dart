import 'dart:async';

import 'package:signalr_netcore/signalr_client.dart';

import '../../core/config.dart';

typedef RideHubHandler = void Function(String event, dynamic args);

class RideHubClient {
  HubConnection? _hub;
  final _handlers = <RideHubHandler>[];

  bool get isConnected => _hub?.state == HubConnectionState.Connected;

  void onEvent(RideHubHandler handler) => _handlers.add(handler);

  Future<void> connect(String token) async {
    await disconnect();
    final url = '${AppConfig.apiBaseUrl}/hubs/ride';
    _hub = HubConnectionBuilder()
        .withUrl(
          url,
          options: HttpConnectionOptions(
            accessTokenFactory: () async => token,
          ),
        )
        .withAutomaticReconnect()
        .build();

    for (final name in [
      'RideOffered',
      'RideAccepted',
      'RideStatus',
      'DriverLocation',
      'DriverLocationPing',
      'InfakRequested',
    ]) {
      _hub!.on(name, (args) {
        for (final h in _handlers) {
          h(name, args);
        }
      });
    }

    await _hub!.start();
  }

  Future<void> joinRide(int rideId) async {
    if (_hub?.state != HubConnectionState.Connected) return;
    await _hub!.invoke('JoinRide', args: <Object>[rideId]);
  }

  Future<void> disconnect() async {
    final h = _hub;
    _hub = null;
    if (h != null) {
      try {
        await h.stop();
      } catch (_) {}
    }
  }
}
