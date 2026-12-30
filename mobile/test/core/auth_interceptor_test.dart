import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:nuzul_app/core/network/api_paths.dart';
import 'package:nuzul_app/core/network/auth_interceptor.dart';
import 'package:nuzul_app/core/session/session_events.dart';
import 'package:nuzul_app/core/session/token_store.dart';

import '../support/fakes.dart';

void main() {
  late TokenStore store;
  late SessionEvents events;
  late FakeServer server;
  late Dio client;
  late int expired;

  /// الخادم يقبل رمز new فقط، والتجديد يعيده
  Future<(int, Object?)> Function(RequestOptions) api({int refreshStatus = 200, int resourceStatus = 200}) => (request) async {
        if (request.path == ApiPaths.refresh) {
          return (refreshStatus, {'data': tokens('new').toJson()});
        }
        final accepted = request.headers['Authorization'] == 'Bearer access-new';
        return (accepted ? resourceStatus : 401, {'data': 'ok'});
      };

  void connect(Future<(int, Object?)> Function(RequestOptions) reply) {
    server = FakeServer(reply);
    Dio dio() => Dio(BaseOptions(baseUrl: 'https://api.test'))..httpClientAdapter = server;
    client = dio();
    client.interceptors.add(AuthInterceptor(tokens: store, events: events, plainClient: dio()));
  }

  int refreshes() => server.requests.where((r) => r.path == ApiPaths.refresh).length;

  setUp(() {
    store = TokenStore(MemoryStore());
    events = SessionEvents();
    expired = 0;
    events.onExpired.listen((_) => expired++);
  });

  test('a 401 refreshes the session and repeats the request', () async {
    await store.save(tokens('old'));
    connect(api());

    final response = await client.get<Object?>('/bookings');

    expect(response.statusCode, 200);
    expect(refreshes(), 1);
    expect(store.current!.accessToken, 'access-new');
  });

  test('requests failing together share one refresh', () async {
    await store.save(tokens('old'));
    connect(api());

    final responses = await Future.wait([for (var i = 0; i < 5; i++) client.get<Object?>('/bookings/$i')]);

    expect(responses.map((r) => r.statusCode), everyElement(200));
    expect(refreshes(), 1);
  });

  test('a token about to expire is refreshed before the request', () async {
    await store.save(tokens('old', expiresIn: const Duration(seconds: 10)));
    connect(api());

    await client.get<Object?>('/bookings');

    expect(server.requests.map((r) => r.path), [ApiPaths.refresh, '/bookings']);
  });

  test('a rejected refresh ends the session', () async {
    await store.save(tokens('old'));
    connect(api(refreshStatus: 401));

    await expectLater(client.get<Object?>('/bookings'), throwsA(isA<DioException>()));

    expect(store.hasSession, isFalse);
    expect(expired, 1);
  });

  test('a server fault during refresh keeps the session', () async {
    await store.save(tokens('old'));
    connect(api(refreshStatus: 503));

    await expectLater(client.get<Object?>('/bookings'), throwsA(isA<DioException>()));

    expect(store.hasSession, isTrue);
    expect(expired, 0);
  });

  test('an error on the repeated request reaches the caller', () async {
    await store.save(tokens('old'));
    connect(api(resourceStatus: 404));

    final call = client.get<Object?>('/bookings/1').timeout(const Duration(seconds: 3));

    await expectLater(call, throwsA(isA<DioException>().having((e) => e.response?.statusCode, 'status', 404)));
  });
}
