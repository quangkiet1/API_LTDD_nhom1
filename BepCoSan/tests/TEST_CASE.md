# Test case các chức năng của khách

File này do chương trình kiểm thử tự ghi, chạy qua API và SQL Server thật. Lần chạy: 02/01/2027 22:59.

**Đạt 119/119 ca.**

Chạy lại: `dotnet run --project tests/BepCoSan.ApiChecks -- KHACH http://localhost:5080`

| Mã | Kiểm tra | Mong đợi | Thực tế | Kết quả |
|---|---|---|---|---|
| TK01 | Đăng ký tài khoản mới | HTTP 201, không trả mật khẩu | HTTP 201 | Đạt |
| TK02 | Đăng ký email đã có, viết hoa | HTTP 409 | HTTP 409 | Đạt |
| TK03 | Đăng ký email sai dạng | HTTP 400 | HTTP 400 | Đạt |
| TK04 | Đăng ký mật khẩu 7 ký tự | HTTP 400 | HTTP 400 | Đạt |
| TK05 | Đăng ký tên toàn khoảng trắng | HTTP 400 | HTTP 400 | Đạt |
| TK06 | Đăng nhập sai mật khẩu và đăng nhập email lạ | Cùng HTTP 401, cùng câu báo lỗi | HTTP 401 và 401 | Đạt |
| TK07 | Access token hỏng hoặc không có token | HTTP 401 | HTTP 401 và 401 | Đạt |
| TK08 | Mở lại app, tự đăng nhập bằng refresh token | HTTP 200, token mới dùng được, hạn dời thêm 90 ngày | HTTP 200, hạn còn 90 ngày | Đạt |
| TK09 | Refresh token bịa | HTTP 401 | HTTP 401 | Đạt |
| TK10 | Database chỉ lưu mã băm của refresh token | Không tìm thấy token gốc | Chỉ có mã băm | Đạt |
| TK11 | Đăng xuất điện thoại, máy tính bảng vẫn dùng được | Điện thoại 401, máy tính bảng 200 | 401 và 200 | Đạt |
| TK12 | Quá 90 ngày không mở app | HTTP 401, phải đăng nhập lại | HTTP 401 | Đạt |
| PQ01 | Gọi mọi API cá nhân mà không đăng nhập | Tất cả HTTP 401 | 30/30 API trả 401 | Đạt |
| PQ02 | Người khác xem, sửa, xóa, so tủ, nấu, thích món riêng của mình | Tất cả HTTP 404 | 404, 404, 404, 404, 404, 404, 404, 404, 404 | Đạt |
| PQ03 | Món riêng có lẫn vào danh sách, gợi ý của người khác không | Chỉ chủ món thấy | Chủ thấy: True, lộ ra ngoài: False | Đạt |
| PQ04 | Khách sửa món có sẵn của app | HTTP 403, recipe_read_only | HTTP 403, recipe_read_only | Đạt |
| PQ05 | Khách xóa món có sẵn của app | HTTP 403, recipe_read_only | HTTP 403, recipe_read_only | Đạt |
| TL01 | Thêm số lượng 0, âm, 3 số lẻ, quá lớn | Tất cả HTTP 400 | 400, 400, 400, 400 | Đạt |
| TL02 | Thêm nguyên liệu không có trong danh mục | HTTP 404 | HTTP 404 | Đạt |
| TL03 | Thêm tỏi lần đầu | HTTP 201 | HTTP 201 | Đạt |
| TL04 | Thêm tỏi khi tủ đang còn tỏi | HTTP 409 | HTTP 409 | Đạt |
| TL05 | Nấu hết rồi thêm lại đồ đang còn 0 | HTTP 201, số mới là 20 | HTTP 201, từ 0 thành 20 | Đạt |
| TL06 | Đồ đã hết hạn có được tính là đủ không | Không tính, báo riêng số đã hết hạn | Có 0 g, hết hạn 500 g | Đạt |
| TL07 | Mua rau mới khi rau cũ đã hết hạn | Bỏ 500 g cũ, tủ còn 300 g với hạn mới | Bỏ 500 g, còn 300 g, hạn 2099-05-01 | Đạt |
| TL08 | Mua thêm rau có hạn xa hơn rau đang có | Giữ hạn gần nhất | 400 g, hạn 2099-05-01 | Đạt |
| MA01 | Kỹ thuật trong bước 1 canh chua đúng thứ tự làm | Làm sạch cá, Cắt khúc | Làm sạch cá, Cắt khúc | Đạt |
| MA02 | Cỡ cắt theo đúng nguyên liệu | Cá dày 3 cm, thơm dày 1 cm, ớt dày 3 mm | Cá dày 3 cm, thơm dày 1 cm, ớt dày 3 mm | Đạt |
| MA03 | Bước nêm ghi rõ lượng | Nước mắm 30 ml, đường 20 g | Nước mắm 30 ml, đường 20 g | Đạt |
| MA04 | Khách thêm món, chỉ nhập số phút nhanh | HTTP 201, tự điền số còn lại, xếp lịch được | HTTP 201, nhanh 4 phút, chậm 6 phút | Đạt |
| MA05 | Thêm món với dữ liệu sai (9 kiểu) | Tất cả HTTP 400 | 400, 400, 400, 400, 400, 400, 400, 400, 400 | Đạt |
| MA06 | Khách sửa món của mình | HTTP 200, giữ mã, đổi tên và số bước | HTTP 200, Trứng xào mới, 1 bước | Đạt |
| MA07 | Sửa, xóa món đang nấu dở | Cùng HTTP 409 | HTTP 409 và 409 | Đạt |
| MA08 | Nấu món tự thêm từ đầu tới cuối, rồi sửa món | Buổi nấu done, sửa được HTTP 200 | done, HTTP 200 | Đạt |
| MA09 | Thích một món hai lần | HTTP 204 cả hai, danh sách chỉ có 1 dòng | HTTP 204, 204, 1 dòng | Đạt |
| MA10 | Thích món có sẵn, người khác có bị đánh dấu theo không | Chỉ mình thấy dấu thích | Mình: True, người khác: False, sau khi bỏ: False | Đạt |
| MA11 | Thích món không tồn tại | HTTP 404, recipe_not_found | HTTP 404, recipe_not_found | Đạt |
| MA12 | Xóa món đã từng nấu | HTTP 204, mất khỏi danh sách và yêu thích, lịch sử vẫn còn tên | HTTP 204, đã ẩn: True, lịch sử: Trứng xào cà chua | Đạt |
| GY01 | Gợi ý khi tủ trống | Không món nào nấu được | 12 món, nấu được 0 | Đạt |
| GY02 | Tủ đủ đồ xào rau muống | Rau muống đứng đầu, đủ 100% | Rau muống xào tỏi, 100% | Đạt |
| GY03 | Thiếu dầu hào (thành phần phụ) | Vẫn báo nấu được, ghi rõ thiếu dầu hào | Nấu được: True, thiếu Dầu hào | Đạt |
| GY04 | Cùng cái tủ đó nhưng nấu cho 6 người | Không đủ, thiếu 500 g rau muống | Thiếu 500 g | Đạt |
| GY05 | Rau muống còn 1 ngày là hết hạn | Có tên trong mục sắp hết hạn | Rau muống | Đạt |
| GY06 | Rau muống đã hết hạn | Không gợi ý là nấu được | Nấu được: False | Đạt |
| GY07 | Gợi ý cho 0 người | HTTP 400 | HTTP 400 | Đạt |
| BO01 | Thiếu cá: so tủ một món và so tủ cả mâm | Cùng báo không nấu được | False và False | Đạt |
| BO02 | Người ăn dị ứng cá, chọn bỏ cá lóc (thành phần chính) | HTTP 409, main_ingredient_required | HTTP 409, main_ingredient_required | Đạt |
| BO03 | Chỉ thiếu ớt (thành phần phụ) | Cả hai API cùng báo nấu được | True và True | Đạt |
| BO04 | Đi chợ sau khi chọn bỏ ớt | Danh sách đi chợ không có ớt | 0 mục | Đạt |
| BO05 | Bỏ nguyên liệu món không có | HTTP 400, skip_ingredient_invalid | HTTP 400, skip_ingredient_invalid | Đạt |
| BO06 | Bỏ hết nguyên liệu của món | HTTP 409, main_ingredient_required | HTTP 409, main_ingredient_required | Đạt |
| BO07 | Gửi danh sách món có phần tử rỗng vào 3 API | Tất cả HTTP 400 | 400, 400, 400 | Đạt |
| BO08 | Nấu canh chua bỏ tỏi, dầu ăn và ớt, từ đầu tới cuối | Mất bước phi tỏi, không câu nào nhắc ớt, không trừ tỏi trong tủ | done, còn bước phi tỏi: False, còn nhắc ớt: False, tỏi 30→30 g, cá 1800→1200 g | Đạt |
| BO09 | Bỏ thành phần chính ở 3 chỗ: tạo buổi nấu, đang soạn đồ, bấm "đã nấu" | Cả ba HTTP 409, cùng câu báo lỗi | 409, 409, 409, Cá lóc là thành phần chính, thiếu thì không còn là Canh chua cá lóc. Hãy đi chợ hoặc chọn món khác. | Đạt |
| BO10 | Hết dầu hào, thay bằng nước mắm khi xào rau | Câu xào chỉ nhắc nước mắm, gộp thành 17,5 ml | "Cho nước mắm vào, đảo đều.", 17,5 ml | Đạt |
| BO11 | Bấm "đã nấu" nhanh, bỏ ớt | HTTP 200, trừ cá 600 g | HTTP 200, trừ 600 g | Đạt |
| BO12 | Thay thành phần chính (me) bằng chanh | HTTP 409, so tủ cũng không gợi ý thay | HTTP 409, substitute_not_allowed, 0 gợi ý | Đạt |
| BO13 | Nấu canh chua chỉ còn thành phần chính, bỏ hết 11 đồ phụ và gia vị | Mất bước phi tỏi và cho rau củ, không nhắc đồ đã bỏ, nấu nhanh hơn, vẫn có bước tắt bếp | Còn bước 1,4,5,6,7,9,10, còn nhắc: không, 53 còn 35 phút | Đạt |
| BO14 | Bỏ tỏi, dầu ăn, ớt trong buổi nấu rồi xem lại công thức gốc | Công thức gốc không đổi một chữ. Lấy lại nguyên liệu thì buổi nấu như ban đầu | Công thức giữ nguyên: True, buổi nấu như ban đầu: True | Đạt |
| BO15 | Bỏ một phần trong câu có nhiều nguyên liệu | Bỏ cà chua thì câu còn thơm, đậu bắp và ớt | Rửa thơm (dứa), đậu bắp và ớt dưới vòi nước. | Đạt |
| BO16 | Món khách tự viết, cà chua là đồ phụ, bỏ cà chua | Giữ nguyên câu của khách, ghi thêm là đã bỏ, vẫn còn bước tắt bếp | 3 bước, "Cắt múi cà chua, đập trứng ra tô. (Đã bỏ Cà chua, bỏ qua phần này.)" | Đạt |
| BO17 | Hướng dẫn 2 món mẫu: rửa trước khi cắt, bước nào cũng có dấu hiệu xong | Đúng hết, không sót dấu ngoặc {} | 17/17 bước có dấu hiệu, rửa trước: True, sót ngoặc: False | Đạt |
| GN01 | Bật bếp mâm 2 món, tủ có đúng 55 ml nước mắm | Tủ còn 0, giữ 55: canh 45, rau 10 | Tủ 0, giữ 55: canh 45, rau 10 | Đạt |
| GN02 | Đang nấu thì bấm "đã nấu" món khác, xóa cá, sửa nước mắm trong tủ | Món khác báo thiếu. Buổi nấu vẫn xong, không đụng tới 5 ml vừa nhập | Món khác HTTP 409, buổi nấu done, nước mắm còn 5, cá còn 0 | Đạt |
| GN03 | Xong rau rồi hủy, hủy hai lần | Rau coi như đã dùng, đồ của canh trả lại đúng một lần, đúng hạn cũ | Cá 600 g hạn giữ nguyên, nước mắm 45 ml, rau muống 0 g | Đạt |
| GN04 | Đang nấu thì mua thêm cá hạn xa hơn, rồi hủy | Cộng lại 900 g, lấy hạn gần nhất | 900 g, hạn gần nhất | Đạt |
| GN05 | Phần đang giữ hết hạn, trong tủ đã có cá mới, rồi hủy | Chỉ còn 300 g cá mới, không trộn đồ hết hạn | 300 g | Đạt |
| GN06 | Bật bếp và bấm "đã nấu" cùng một món cùng lúc, tủ chỉ đủ một lần | Đúng một cái được, cá không âm và không mất | 200/409, 409/200, 409/200, 409/200, 409/200 | Đạt |
| GN07 | Cần 10 g hành lá, tủ chỉ có 4 g, tick hết rồi bật bếp | HTTP 409, ghi rõ hành lá thiếu 6 g | HTTP 409, Tủ không đủ: Hành lá thiếu 6 g. | Đạt |
| GN08 | Buổi nấu đang bị khóa (như lúc xếp lịch lâu) thì có sửa được tủ không. Tủ bị khóa thì có tạo được buổi nấu không | Cả hai đều được ngay | Sửa tủ HTTP 204, tạo buổi nấu HTTP 201 | Đạt |
| PH01 | Gợi ý báo nấu được (thiếu dầu hào), bấm "đã nấu" luôn, không gửi skipIngredientIds | HTTP 200, báo dầu hào không dùng, rau trừ về 0 | canCook True, HTTP 200, không dùng: Dầu hào | Đạt |
| PH02 | Lấy skipIngredientIds của phần gợi ý để tạo buổi nấu | Nấu được tới cuối | Bỏ dau_hao, done | Đạt |
| PH03 | Không ăn được cá và dầu hào, xin gợi ý món khác | Không còn canh chua, rau muống vẫn có và tự bỏ dầu hào | Còn 11 món, rau muống bỏ dau_hao,muoi,nuoc_mam | Đạt |
| PH04 | Dầu hào là chính ở món bò (20 ml), là phụ ở rau muống (15 ml) | Chỉ gợi ý thay 15 ml của rau, tức 7,5 ml nước mắm | Cần thay 7,5 ml, bỏ được ở: rau_muong_xao_toi | Đạt |
| PH05 | Tủ có 15 ml nước mắm, rau muống đã cần 10 ml | Chỉ còn 5 ml để thay, báo không đủ | Còn 5 ml, đủ: False | Đạt |
| PH06 | Tủ có đúng 20 ml dầu hào cho món bò | canCook = true (bỏ ở rau là nấu được), còn 19 ml thì false | 20 ml: True, 19 ml: False | Đạt |
| PH08 | Nhà hết nước mắm, đường, muối, có đủ cá và me, xem canh chua | Vẫn gợi ý là nấu được, bấm "đã nấu" được. Hết me thì không | Hết gia vị: True, HTTP 200, 3 thứ không dùng. Hết me: False | Đạt |
| PH07 | Thêm món mà mọi nguyên liệu đều là đồ phụ | HTTP 400 | HTTP 400, Món phải có ít nhất một thành phần chính. | Đạt |
| NN01 | Mâm 2 món, so một người nấu với hai người nấu, đủ 8 cách | Hai người luôn nhanh hơn | nhanh xen kẽ 1 bếp 71→56; nhanh xen kẽ 2 bếp 62→45; nhanh từng món 1 bếp 71→63; nhanh từng món 2 bếp 71→63; chậm xen kẽ 1 bếp 106→89; chậm xen kẽ 2 bếp 94→70; chậm từng món 1 bếp 106→94; chậm từng món 2 bếp 106→94 | Đạt |
| NN02 | Lịch hai người: ai cũng chỉ làm một việc mỗi lúc, bước trước xong mới tới bước sau | Không vi phạm | Người 1: 9 việc, người 2: 8 việc, trùng tay: False, sai thứ tự: False | Đạt |
| NN03 | Chọn 3 người nấu | HTTP 400 | HTTP 400 | Đạt |
| NN04 | Hai người nấu từ đầu tới cuối, mỗi người bấm theo việc của mình | Xong, người này có lúc phải đợi người kia, trừ cá 600 g | done, có lúc đợi: True, trừ 600 g | Đạt |
| NN05 | Hai người nấu, người 1 bận 20 phút | Người 2 làm thay, không phải tắt bếp | HTTP 200, người 2 làm hết việc trong 20 phút tới: True, phải tắt bếp: False | Đạt |
| NN06 | Một người nấu mà báo người số 2 bận | HTTP 400, cook_not_found | HTTP 400, cook_not_found | Đạt |
| CN01 | Kho cá (2 phút tay, 18 phút chờ) mà quên bấm Xong | Sau 5 phút hỏi lại, sau 60 phút báo quá giờ | 1 phút: không có nồi, 5 phút: confirm, 60 phút: overdue | Đạt |
| CN02 | Nhớ ra, bấm Xong kèm "xong từ 10 phút trước" | Còn 8 phút, không phải đợi lại 18 phút | Còn 8 phút | Đạt |
| CN03 | Khai xong từ 200 phút trước, trong khi việc mới giao 12 phút. Khai số âm | Tính từ lúc giao việc, còn 6 phút. Số âm: HTTP 400 | Còn 6 phút, HTTP 400 | Đạt |
| CN04 | Kho được 2 phút thì bận 30 phút, về trễ 1 phút | Báo tắt bếp. Về thì bật lại, nấu thêm 16 phút, chưa giao việc tắt bếp | turn_off, về: off thiếu 16 phút, bật lại: còn 16 phút, đủ giờ: việc 3 | Đạt |
| CN05 | Báo bận 30 phút nhưng 5 phút sau đã về | Nấu thêm 16 phút, lịch lùi ít hơn lúc báo bận | Còn 16 phút, trễ 13 → 4 phút | Đạt |
| CN06 | Bận 5 phút, nồi còn chịu được | Không phải tắt bếp, hết giờ bận thì tự chạy tiếp | cooking, sau 18 phút: ready, việc 3 | Đạt |
| CN07 | Đang bật bếp dở, chưa bấm Xong, thì bận 40 phút | Vẫn báo tắt bếp. Về thì giao lại đúng việc đó, không báo nhầm là quá giờ | turn_off, off, về: việc 2, không có nồi | Đạt |
| CN08 | Đủ 18 phút mà cá còn hồng, bấm nấu thêm 3 phút | Đếm lại 3 phút, giờ ăn lùi theo, hết 3 phút mới giao việc tắt bếp | Còn 3 phút, trễ 1 → 4 phút, sau đó: ready | Đạt |
| CN09 | Nấu thêm sai cách: 0 phút, việc không trên bếp, việc chưa bấm Xong, việc không có, bếp đang tắt, người khác bấm | 400, 409, 409, 404, 409, 404 | 400, 409, 409, 404, 409, 404 | Đạt |
| CN10 | Kho 18 phút, lật cá một lần | Nhắc đúng 1 lần ở phút 9, có chữ "Lật cá một lần." | 1 lần, phút 9, sau đó còn 0 | Đạt |
| CN11 | Tắt bếp 20 phút rồi bật lại, giờ nhắc lật cá | Đang tắt thì không nhắc. Bật lại thì nhắc sau 7 phút | Đang tắt: 0 lời nhắc, bật lại: phút 7 | Đạt |
| CN12 | Ninh 65 phút, hớt bọt mỗi 15 phút | Nhắc 4 lần: phút 15, 30, 45, 60 | Phút 15, 30, 45, 60 | Đạt |
| CN13 | Thêm món: nhắc muộn hơn giờ chờ, có số phút mà không ghi nhắc gì, có chữ mà không có số phút | Cả ba HTTP 400 | 400, 400, 400 | Đạt |
| CN14 | Nấu mâm 2 món đúng theo hướng dẫn từ đầu tới cuối, xem từng phút | Xong, không lần nào báo quá giờ hay hỏi lại | done sau 67 phút, báo nhầm 0 lần  | Đạt |
| DV01 | Canh chua ghi gia vị bằng muỗng | Mắm 3 muỗng canh, đường 2½ muỗng canh, muối 1 muỗng cà phê, tỏi 2 tép | Mắm 3 muỗng canh, đường 2½ muỗng canh, muối 1 muỗng cà phê, tỏi 2 tép | Đạt |
| DV02 | Bước nêm canh chua, cho trước 2 phần | Mắm 2 muỗng canh, đường 1 muỗng canh và 2 muỗng cà phê | Mắm 2 muỗng canh, đường 1 muỗng canh và 2 muỗng cà phê | Đạt |
| DV03 | Mọi lượng trong 11 món đổi sang muỗng, vá lệch bao nhiêu | Không quá 25%, lệch quá 5% phải ghi "khoảng" | 73 dòng, lệch nhiều nhất 17% | Đạt |
| DV04 | Khách thêm món, nhập 2 muỗng canh nước mắm | Database lưu 30 ml, trả lại đúng 2 muỗng canh | 30 ml, 2 muỗng canh | Đạt |
| DV05 | Nhập 4 muỗng canh thì giữ đúng chữ người nhập, không đổi thành 1 vá | 4 muỗng canh | 4 muỗng canh | Đạt |
| DV06 | Nhập thẳng 60 ml, không chọn đơn vị | Lưu 60 ml, hiện 1 vá | 60 ml, 1 vá | Đạt |
| DV07 | Món 3 muỗng canh mắm, bước này dùng 1 muỗng canh | Bước hiện 1 muỗng canh | 1 muỗng canh | Đạt |
| DV08 | Nhập sai: đong thịt bằng muỗng, đơn vị lạ, bước dùng nhiều hơn món, ghi cả % lẫn số lượng, số muỗng âm | Tất cả HTTP 400 | 400, 400, 400, 400, 400 | Đạt |
| DV09 | Nấu canh chua cho 8 người | Nước mắm 1½ vá (90 ml) ở phần soạn đồ và bước nêm 1 vá | Soạn 1½ vá, nêm 1 vá | Đạt |
| DV10 | Mọi hình lửa, kỹ thuật, đơn vị tải được từ backend | Tất cả HTTP 200 | 30 hình | Đạt |
| DV11 | Cá cắt khúc 3 cm có dùng nhầm hình 4–5 cm không | Hình riêng cat_khuc_ca, so với 2 ngón tay khép lại | dày 3 cm, 2 ngón tay khép lại, images/techniques/cat_khuc_ca.png | Đạt |
| TG01 | Làm cá cho 2, 4, 8 người, chế độ fast (10% mỗi người) | 7, 8, 12 phút | 7, 8, 12 phút | Đạt |
| TG02 | Làm cá cho 2, 4, 8 người, chế độ slow (15% mỗi người) | 9, 12, 20 phút | 9, 12, 20 phút | Đạt |
| TG03 | Phi tỏi cho 2 người và 8 người | Cùng 2 phút, vì bước này không phụ thuộc số người | 2 và 2 phút | Đạt |
| TG04 | Xếp lịch mâm 2 món cho 1, 2, 4, 8, 12, 20 người, đủ các chế độ và 1–2 bếp | Xếp được hết, trừ ca TG05 | 47/47 cách xếp được | Đạt |
| TG05 | 20 người, nấu chậm xen kẽ, chỉ 1 bếp (rau chần để quá 60 phút) | HTTP 409 schedule_not_found, nấu từng món thì HTTP 201 | HTTP 409 schedule_not_found, từng món HTTP 201 | Đạt |
| TG06 | Mâm 2 món cho 1 tới 8 người, nấu nhanh xen kẽ 2 bếp | Nhiều người hơn thì không nhanh hơn | 55, 58, 61, 63, 68, 71, 77 phút | Đạt |
| TG07 | Nấu chậm với 1 bếp: xen kẽ so với từng món | Xen kẽ không lâu hơn | 109 và 109 phút | Đạt |
| LS01 | Lịch sử của tài khoản mới | Trống | 0 dòng | Đạt |
| LS02 | Nấu 1 buổi, bấm "đã nấu" 1 lần, hủy 1 buổi | 2 dòng, mới nhất đứng đầu, không có buổi đã hủy | quick, session | Đạt |
| LS03 | Chia trang, mỗi trang 1 dòng | Trang 1 và 2 khác nhau, trang 3 trống, tổng 2 | Tổng 2, trang 3 có 0 dòng | Đạt |
| LS04 | Số trang 0 | HTTP 400 | HTTP 400 | Đạt |
