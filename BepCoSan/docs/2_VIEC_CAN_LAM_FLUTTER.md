# File 2: Làm giao diện Flutter thì cần làm gì

Backend đã có đủ API cho các chức năng dưới đây. Phần Flutter **chỉ hiển thị và gửi thao tác**, không tự tính và không lưu dữ liệu riêng. Đây cũng là yêu cầu của thầy: cái gì hiện trên app thì phải có trong database và API.

File khác: [danh sách API](1_CHUC_NANG_VA_API.md), [tình huống và hướng dẫn dùng](3_TINH_HUONG_VA_HUONG_DAN.md).

## 1. Thứ tự làm

| Đợt | Làm gì | Xong khi |
|---|---|---|
| **1. Nền** | Tạo project, `ApiClient`, đăng ký, đăng nhập, tự đăng nhập | Tắt app mở lại vẫn vào được |
| **2. Luồng chính** | Tủ lạnh, Trang chủ, Chi tiết món, Chọn mâm, So tủ, Soạn đồ, Nấu | Nấu được canh chua và rau muống từ đầu tới lúc trừ tủ |
| **3. Bổ trợ** | Đi chợ, Từ điển hình | Thiếu đồ thì mua, mua xong tủ tăng |
| **4. Thêm** | Món của tôi, Yêu thích, Lịch sử, Tài khoản | Còn thời gian thì làm |

Hết đợt 2 là đã demo được phần hay nhất. Chưa xong đợt 2 thì đừng làm đợt 4.

## 2. Chia thư mục

Giống cách chia ở bài tập trên lớp:

```
lib/
  main.dart
  config/config_url.dart      địa chỉ server
  services/api_client.dart    gọi API, gắn token, tự làm mới token
  services/..._service.dart   mỗi nhóm API một file
  models/                     đổi JSON thành class
  screens/                    mỗi màn hình một file
  widgets/                    phần dùng lại: thẻ món, ô nguyên liệu, hình kỹ thuật
```

| Gói | Dùng để |
|---|---|
| `http` | Gọi API |
| `flutter_dotenv` | Đọc địa chỉ server từ file `.env` |
| `flutter_secure_storage` | Cất refresh token. Không dùng `shared_preferences`, vì nó không mã hóa |
| `uuid` | Tạo `requestId` khi bấm "Đã nấu" |

**Địa chỉ server** (chạy backend bằng `dotnet run --launch-profile wifi`):

| Chạy app ở | `BASE_URL` |
|---|---|
| Máy ảo Android | `http://10.0.2.2:5080` |
| Điện thoại thật, cùng Wi-Fi | `http://<IP máy tính>:5080` |
| Trình duyệt trên cùng máy tính | `http://localhost:5080` |

Nhớ khai báo `.env` trong mục `assets` của `pubspec.yaml`, và có quyền `INTERNET` trong `AndroidManifest.xml`.

## 3. Các màn hình cần có

Thanh dưới có 4 mục: **Trang chủ, Tủ lạnh, Đi chợ, Tài khoản**. Đang có buổi nấu dở thì hiện một dải "Đang nấu, bấm để quay lại" ở trên cùng.

### Đợt 1

**M1. Màn hình chờ**
- Gọi `POST auth/refresh`. Được thì gọi tiếp `GET cooking-sessions/current`: có buổi nấu thì vào thẳng màn hình đó, 404 thì vào Trang chủ.
- `refresh` trả 401 thì về Đăng nhập. Mất mạng thì hiện nút "Thử lại", **không** đá ra Đăng nhập.

**M2. Đăng nhập, M3. Đăng ký**
- [ ] Ô email, mật khẩu, nút hiện mật khẩu. Đăng ký có thêm tên.
- [ ] Hiện lỗi từ backend: email đã dùng, mật khẩu ngắn, sai mật khẩu.
- [ ] `register` không trả token, nên đăng ký xong phải gọi `login`.

### Đợt 2

**M4. Trang chủ**: `GET recipes/suggestions`
- [ ] Thẻ món: ảnh, tên, số phút, `matchPercent`, thiếu gì, "sắp hết hạn: ...".
- [ ] Ba nhóm: nấu được ngay (`isEnough`), chỉ thiếu đồ phụ (`canCook`), còn thiếu.
- [ ] Nhãn "Có hướng dẫn" khi `hasTiming = true`.
- [ ] Ô tìm theo tên (lọc trên danh sách đã tải).
- [ ] Nút "Không ăn được": chọn nguyên liệu rồi gọi lại với `exclude`. Món có thứ đó là thành phần chính sẽ biến mất.
- [ ] Bấm Nấu thì gửi kèm `skipIngredientIds` của món.

**M5. Tủ lạnh**: `GET`, `POST`, `PUT`, `DELETE fridge`, `GET ingredients`
- [ ] Danh sách đồ, số lượng, hạn dùng. Ẩn hoặc làm mờ đồ còn 0. Đỏ khi hết hạn, vàng khi còn từ 3 ngày trở xuống.
- [ ] Thêm đồ: chọn từ danh mục, **không cho gõ tên tự do**. Hiện đơn vị g, ml, quả cạnh ô số.
- [ ] Gặp 409 thì mở màn hình sửa của đồ đó.
- [ ] `heldQuantity` lớn hơn 0 thì ghi thêm "đang giữ cho buổi nấu: 600 g".

**M6. Chi tiết món**: `GET recipes/{id}`
- [ ] Nguyên liệu: hiện `easyAmount.text` ("2 muỗng canh"), số g, ml để nhỏ bên cạnh. Tách thành phần chính và phụ theo `isOptional`.
- [ ] Từng bước: nội dung, hình lửa, hình kỹ thuật, `size` cùng `easySize`, "Xong khi: ...".
- [ ] Nút "Nấu theo hướng dẫn" chỉ mở khi `hasTiming = true`. Nút "Đã nấu" luôn có.

**M7. Chọn mâm**
- [ ] Chọn 1–3 món có `hasTiming`, số người từng món (1–20), nhanh hay chậm, từng món hay xen kẽ, 1 hay 2 bếp, 1 hay 2 người nấu (`cooks`).

**M8. So tủ**: `POST recipes/check-many`
- [ ] Mỗi nguyên liệu: cần, có, thiếu, dùng cho món nào.
- [ ] Mỗi dòng thiếu có **Đi chợ**. Nút **Bỏ ra** chỉ hiện với các món nằm trong `optionalInRecipeIds`. Có `substitutes` thì hiện thêm tên đồ thay thế và lời dặn `note`.
- [ ] Bấm "Bỏ ra" thì thêm vào `skipIngredientIds` của món đó rồi gọi lại `check-many`.
- [ ] "Đi chợ" gọi `POST shopping/from-meal`.
- [ ] "Tiếp tục" gọi `POST cooking-sessions`, gửi kèm `skipIngredientIds`.

**M9. Soạn đồ**: `PUT .../ingredients/{ingredientId}`
- [ ] Danh sách tick. Tick gửi `isPrepared`, bỏ ra gửi `isSkipped`, thay thế gửi `useIngredientId`.
- [ ] Hiện tổng số phút `totalMinutes`.
- [ ] Nút "Bật bếp" mở khi mọi dòng đã tick hoặc đã bỏ. Gọi `POST .../start`.
- [ ] Bỏ hoặc lấy lại một thứ thì backend xếp lịch lại: phải vẽ lại `tasks` và `totalMinutes` theo kết quả trả về.
- [ ] Dòng có `isUnused = true` là đồ không còn cần vì bước dùng nó đã mất theo đồ khác: làm mờ, không bắt tick.
- [ ] Chỉ hiện nút thay thế khi `substitutes` có dữ liệu. Thành phần chính không bỏ và không thay được.

**M10. Nấu**: màn hình quan trọng nhất
- [ ] Hiện **một việc**: tên món, tên bước `title`, các việc nhỏ trong `actions` (mỗi dòng một việc, kèm `doneSign`), hình lửa, hình kỹ thuật, lượng nguyên liệu, dấu hiệu xong.
- [ ] Việc cần hiện là `guide.currentTaskOrder`. Null là đang chờ: hiện `message`, đếm ngược tới `nextAt`, và vẫn cho làm sớm `nextTaskOrder`.
- [ ] Các nồi trong `guide.pots`, mỗi bếp một ô, có đếm ngược. Xanh `cooking`, vàng `ready` và `confirm`, đỏ `overdue` và `turn_off`, xám `off`.
- [ ] Nút **Xong**, **Tôi bận** (1–60 phút), **Hủy** (hỏi lại trước khi hủy).
- [ ] Nút **Nấu thêm** ở từng nồi: `POST .../tasks/{taskOrder}/more-time`. `guide.needsReturn` là true thì hiện nút **Tôi về rồi**: `POST .../back`.
- [ ] Chuông nhắc lật, đảo theo `guide.reminders` (`flutter_local_notifications`). Nhận dữ liệu mới thì đặt lại chuông.
- [ ] Nồi `confirm` hoặc `overdue` vì quên bấm: hỏi "Xong từ lúc nào?" rồi gửi `done?minutesAgo=...`.
- [ ] `actions` rỗng (món khách tự viết) thì hiện `content`.
- [ ] Hai người nấu: chia màn hình làm hai nửa theo `guide.cooks`, mỗi nửa một việc và một nút Xong. `waitingForTaskOrder` khác null thì hiện `message` "Đợi người kia xong...". "Tôi bận" gửi kèm `cook`.
- [ ] **App không tự sang bước khác.** Việc làm bằng tay: người nấu bấm Xong. Việc đang nấu: hết giờ thì app kêu và hiện dấu hiệu chín, người nấu nhìn nồi rồi mới bấm.
- [ ] `status = done` thì hiện "Nấu xong", nhắc là đồ đã dùng hết phần giữ. Hủy thì nhắc đồ của món chưa xong đã về lại tủ.
- [ ] Nên có: giữ màn hình sáng, kêu khi nồi chuyển sang vàng hoặc đỏ.
- [ ] Nút Xong thật to, vì tay đang ướt.
- [ ] Nên có: app **đọc to** việc đang làm (`flutter_tts`). Không cần nhận giọng nói nên không sai được.
- [ ] Làm sau cùng, không có cũng được: **nghe lệnh** bằng `speech_to_text`. Chỉ nhận 3 câu: "xong rồi", "đọc lại", "tôi bận". Bấm giữ nút micro mới nghe, nghe được gì thì hiện chữ đó lên, không khớp thì không làm gì. Lệnh gọi đúng API của nút bấm, nên backend không phải thêm gì.

### Đợt 3

**M11. Đi chợ**: `GET`, `POST`, `PUT`, `DELETE shopping`, `POST shopping/{id}/bought`
- [ ] Bấm "Đã mua" thì hỏi số thực mua và hạn dùng.
- [ ] Mua ít hơn cần thì hỏi "Giữ lại phần còn thiếu?" và gửi `keepRemaining`.

**M12. Từ điển hình**: `GET heat-levels`, `techniques`, `measures`
- [ ] Ba mục: lửa, kỹ thuật, dụng cụ đong. Ở màn hình nấu, bấm vào hình thì mở phần giải thích.

### Đợt 4

**M13. Món của tôi**: `POST`, `PUT`, `DELETE recipes`
- [ ] Ô đơn vị lấy từ `measures[]` của nguyên liệu. Chọn muỗng thì gửi `measureId`, chọn g, ml thì bỏ trống.
- [ ] Khi sửa, đổ lại `measureId` và `measureQuantity`.
- [ ] Nhắc: "Điền số phút cho mọi bước thì món này mới nấu theo hướng dẫn được".

**M14. Yêu thích, M15. Lịch sử, M16. Tài khoản**
- [ ] Nút trái tim ở thẻ món. Lịch sử tải thêm khi cuộn. `isAvailable = false` thì không cho bấm vào món.
- [ ] Tài khoản: tên, email, đăng xuất.

## 4. Các quy tắc dễ sai

1. **Không tự tính trên app:** không tự trừ tủ, không tự cộng phần thiếu, không tự xếp lịch. Làm xong thao tác thì lấy kết quả mới từ API.
2. **Buổi nấu chỉ cần một model.** Mọi API của buổi nấu đều trả về toàn bộ buổi, nên thay hết bằng kết quả mới.
3. **Đồng hồ:** đếm tới `readyAt`, không lưu "còn bao nhiêu giây". Giờ điện thoại có thể lệch nên phải bù theo `serverTime`.
4. **Không gọi API mỗi giây.** Chỉ gọi khi bấm nút, khi qua một mốc giờ, và khi mở lại app.
5. **Lỗi có 3 kiểu:** `{code, message}`, `{title}` và `{errors: {...}}`. Hàm `_error` ở dưới đã xử lý cả ba.
6. **204 và 401 có thể không có nội dung**, đừng `jsonDecode` ngay.
7. **Nhiều trường có thể null:** `imageAsset`, `heat`, `burner`, `doneSign`, `size`, `easySize`. Null thì ẩn, đừng hiện chữ "null".
8. **`requestId` của "Đã nấu":** tạo một lần cho mỗi lần bấm, gửi lại thì dùng lại mã cũ. Nhờ vậy mạng chậm cũng không bị trừ hai lần.
9. **Mỗi màn hình phải có đủ 4 trạng thái:** đang tải, trống, lỗi có nút "Thử lại", và có dữ liệu.

## 5. Code mẫu cho hai chỗ khó

Hai đoạn này đã biên dịch được và đã thử bằng `flutter test` với dữ liệu giả. **Chưa chạy trên điện thoại.** `ConfigUrl.api` là `BASE_URL` thêm `/api/`, `ConfigUrl.image(...)` là `BASE_URL` ghép với `imageAsset`.

### `services/api_client.dart`: tự làm mới token khi gặp 401

```dart
import 'dart:convert';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:http/http.dart' as http;
import '../config/config_url.dart';

class ApiException implements Exception {
  final int status;
  final String code;
  final String message;
  ApiException(this.status, this.code, this.message);
  @override
  String toString() => message;
}

class ApiClient {
  static const _storage = FlutterSecureStorage();
  static String? _accessToken;

  // Gọi API. Trả dữ liệu JSON, hoặc ném ApiException có câu báo lỗi.
  static Future<dynamic> send(String method, String path, {Object? body}) async {
    var res = await _once(method, path, body);
    if (res.statusCode == 401 && !path.startsWith('auth/') && await refresh()) {
      res = await _once(method, path, body); // token cũ hết hạn: làm mới rồi gửi lại 1 lần
    }
    final data = res.body.isEmpty ? null : jsonDecode(utf8.decode(res.bodyBytes));
    if (res.statusCode < 300) return data;
    throw _error(res.statusCode, data);
  }

  static Future<http.Response> _once(String method, String path, Object? body) async {
    final req = http.Request(method, Uri.parse('${ConfigUrl.api}$path'));
    req.headers['Content-Type'] = 'application/json';
    if (_accessToken != null) req.headers['Authorization'] = 'Bearer $_accessToken';
    if (body != null) req.body = jsonEncode(body);
    return http.Response.fromStream(await req.send().timeout(const Duration(seconds: 20)));
  }

  static Future<void> login(String email, String password) async =>
      _save(await send('POST', 'auth/login', body: {'email': email, 'password': password}));

  // Tự đăng nhập. Trả false khi phải về màn hình đăng nhập.
  static Future<bool> refresh() async {
    final token = await _storage.read(key: 'refreshToken');
    if (token == null) return false;
    final res = await _once('POST', 'auth/refresh', {'refreshToken': token});
    if (res.statusCode == 401) return false; // quá 90 ngày không mở app
    if (res.statusCode != 200) throw ApiException(res.statusCode, '', 'Máy chủ đang lỗi, thử lại sau.');
    await _save(jsonDecode(res.body));
    return true;
  }

  static Future<void> logout() async {
    final token = await _storage.read(key: 'refreshToken');
    if (token != null) await _once('POST', 'auth/logout', {'refreshToken': token});
    _accessToken = null;
    await _storage.delete(key: 'refreshToken');
  }

  static Future<void> _save(dynamic data) async {
    _accessToken = data['accessToken'];
    await _storage.write(key: 'refreshToken', value: data['refreshToken']);
  }

  // Backend có 3 kiểu lỗi: {code, message}, {title} và {errors: {...}}
  static ApiException _error(int status, dynamic data) {
    if (data is! Map) return ApiException(status, '', 'Có lỗi xảy ra ($status).');
    final errors = data['errors'];
    final message = errors is Map && errors.isNotEmpty
        ? (errors.values.first as List).first
        : data['message'] ?? data['title'] ?? 'Có lỗi xảy ra ($status).';
    return ApiException(status, data['code'] ?? '', message);
  }
}
```

Dùng ở màn hình khác:

```dart
final mon = await ApiClient.send('GET', 'recipes/suggestions?servings=4');
```

### `screens/cooking_screen.dart`: bản khung của màn hình nấu

Mới có phần chạy đúng, chưa trang trí. Còn thiếu hình lửa, màu của nồi, chuông nhắc, nút Hủy và màn hình cho hai người nấu.

```dart
import 'dart:async';
import 'package:flutter/material.dart';
import '../config/config_url.dart';
import '../services/api_client.dart';

class CookingScreen extends StatefulWidget {
  final Map<String, dynamic> session; // kết quả của start hoặc current
  const CookingScreen({super.key, required this.session});
  @override
  State<CookingScreen> createState() => _CookingScreenState();
}

class _CookingScreenState extends State<CookingScreen> with WidgetsBindingObserver {
  late Map<String, dynamic> session;
  Duration lech = Duration.zero; // giờ server trừ giờ điện thoại
  Timer? dongHo;
  DateTime? lanGoiCuoi;

  @override
  void initState() {
    super.initState();
    _nhan(widget.session);
    WidgetsBinding.instance.addObserver(this);
    dongHo = Timer.periodic(const Duration(seconds: 1), (_) => _moiGiay());
  }

  @override
  void dispose() {
    dongHo?.cancel();
    WidgetsBinding.instance.removeObserver(this);
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) _goi('GET', ''); // mở lại app
  }

  DateTime get gio => DateTime.now().toUtc().add(lech);

  void _nhan(Map<String, dynamic> moi) {
    session = moi;
    lech = DateTime.parse(moi['serverTime']).difference(DateTime.now().toUtc());
    lanGoiCuoi = DateTime.parse(moi['serverTime']);
  }

  // Mỗi giây chỉ vẽ lại. Chỉ gọi API khi vừa qua một mốc giờ.
  void _moiGiay() {
    final guide = session['guide'];
    if (guide == null) return;
    final moc = [guide['nextAt'], for (final n in guide['reminders']) n['at'], for (final p in guide['pots']) ...[p['readyAt'], p['deadlineAt']]];
    final quaMoc = moc.whereType<String>().map(DateTime.parse)
        .any((m) => m.isAfter(lanGoiCuoi!) && !m.isAfter(gio));
    if (quaMoc) {
      lanGoiCuoi = gio;
      _goi('GET', '');
    }
    setState(() {});
  }

  Future<void> _goi(String method, String duoi, {Object? body}) async {
    try {
      final moi = await ApiClient.send(method, 'cooking-sessions/${session['sessionId']}$duoi', body: body);
      if (mounted) setState(() => _nhan(moi));
    } on ApiException catch (e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  String _conLai(String den) {
    final d = DateTime.parse(den).difference(gio);
    if (d.isNegative) return '0:00';
    return '${d.inMinutes}:${(d.inSeconds % 60).toString().padLeft(2, '0')}';
  }

  @override
  Widget build(BuildContext context) {
    final guide = session['guide'];
    if (guide == null) return const Scaffold(body: Center(child: Text('Nấu xong rồi!')));
    final so = guide['currentTaskOrder'] ?? guide['nextTaskOrder']; // đang chờ vẫn cho làm sớm
    final viec = (session['tasks'] as List).where((t) => t['taskOrder'] == so).firstOrNull;
    return Scaffold(
      appBar: AppBar(title: Text(viec?['recipeName'] ?? 'Đang nấu')),
      body: ListView(padding: const EdgeInsets.all(16), children: [
        for (final p in guide['pots']) ...[
          Text('${p['message']} ${p['state'] == 'cooking' ? _conLai(p['readyAt']) : ''}'),
          if (p['state'] == 'ready' || p['state'] == 'cooking')
            TextButton(
              onPressed: () => _goi('POST', '/tasks/${p['taskOrder']}/more-time', body: {'minutes': 3}),
              child: const Text('Nấu thêm 3 phút'),
            ),
        ],
        for (final n in guide['reminders']) Text('${n['recipeName']}: ${n['text']} ${_conLai(n['at'])}'),
        if (guide['needsReturn'] == true)
          ElevatedButton(onPressed: () => _goi('POST', '/back'), child: const Text('Tôi về rồi')),
        if (viec != null) ...[
          if (viec['title'] != null) Text(viec['title'], style: const TextStyle(fontSize: 24)),
          if ((viec['actions'] as List).isEmpty) Text(viec['content'], style: const TextStyle(fontSize: 20)),
          for (final a in viec['actions'])
            ListTile(
              leading: Text('${a['sortOrder']}'),
              title: Text(a['content']),
              subtitle: a['doneSign'] == null ? null : Text('Xong khi: ${a['doneSign']}'),
            ),
          for (final k in viec['techniques'])
            if (k['imageAsset'] != null) Image.network(ConfigUrl.image(k['imageAsset'])),
          for (final n in viec['ingredients'])
            if (!n['isSkipped']) Text('${n['name']}: ${n['easyAmount']?['text'] ?? '${n['quantity']} ${n['unit']}'}'),
          if ((viec['actions'] as List).isEmpty && viec['doneSign'] != null) Text('Xong khi: ${viec['doneSign']}'),
          ElevatedButton(onPressed: () => _goi('PUT', '/tasks/$so/done'), child: const Text('Xong')),
        ],
        TextButton(
          onPressed: () => _goi('POST', '/busy', body: {'minutes': 10}),
          child: const Text('Tôi bận 10 phút'),
        ),
      ]),
    );
  }
}
```

## 6. Câu hỏi vấn đáp về Flutter

**Dữ liệu trên màn hình nấu lấy từ đâu?** Từ `GET /api/cooking-sessions/{id}`. Backend đọc lịch trong database, chọn việc cần làm ngay rồi trả về. App chỉ vẽ ra.

**Đồng hồ đếm ngược chạy ở đâu?** Trên điện thoại, nhưng mốc giờ `readyAt` là của backend. App lấy `readyAt` trừ giờ hiện tại, mỗi giây vẽ lại một lần.

**Vì sao app không tự chuyển bước?** Mỗi người làm nhanh chậm khác nhau. App tự chuyển lúc rau chưa rửa sạch hay cá chưa chín thì món hỏng. Đồng hồ chỉ nhắc, người nấu nhìn dấu hiệu rồi mới bấm.

**Tắt app thì đồng hồ có sai không?** Không. App không đếm lùi từng giây rồi lưu lại, nó tính lại từ mốc giờ mỗi lần mở.

**Token hết hạn giữa chừng thì sao?** API trả 401, `ApiClient` dùng refresh token xin token mới rồi gửi lại đúng request đó. Người dùng không thấy gì.

**Vì sao cần hai token?** Access token gửi đi liên tục nên chỉ sống 60 phút, lộ ra thì cũng mau hết hạn. Refresh token sống 90 ngày, chỉ gửi khi xin token mới hoặc đăng xuất.

## 7. Thử trước khi nộp

- [ ] Chạy hết kịch bản demo ở mục 4 của [file 3](3_TINH_HUONG_VA_HUONG_DAN.md) trên đúng chiếc điện thoại sẽ mang đi.
- [ ] Tắt app giữa lúc nấu rồi mở lại.
- [ ] Tắt Wi-Fi rồi bấm vài nút: app báo lỗi, không văng ra.
- [ ] Đăng nhập tài khoản khác: không thấy tủ và món riêng của tài khoản cũ.
- [ ] Nấu xong mở tủ: số đã giảm đúng.
