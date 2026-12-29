# Hướng dẫn nhanh: Chế độ Auto

## Phím tắt và điều khiển
- **F6**: Bật / tắt nhanh chế độ Auto (nhớ mức gần nhất).
- **F7** (hoặc chuột phải lên nút **Auto** trên thanh kỹ năng): Mở bảng **Chế Độ Auto**.
- **Chuột trái** lên nút **Auto** trên thanh kỹ năng: Chuyển lần lượt 4 mức: **Tắt → Sinh tồn → Chiến đấu → Treo máy**.
- **Chuột phải** lên từng ô kỹ năng trên thanh hành động: Bật / tắt Auto cho riêng chiêu đó (với chiêu đánh thường tự động kiểu Cold Arrows, giữ **Shift + chuột phải**).

- Bấm chuột trái lên boss để xem cẩm nang. Chuột phải, A-click và Auto chọn mục tiêu để đánh mà không mở bảng.

## Ba mức Auto

Khi Auto **Tắt**, nhân vật vẫn tự uống thuốc sinh lực và nội lực có trong túi theo ngưỡng ở F7 (mặc định dưới 65% và 40%). Chiêu cứu nguy chỉ bật từ mức Sinh tồn.
1. **Sinh tồn**: Tự uống thuốc sinh lực (mặc định < 65%) và nội lực (< 40%) theo cấp/chuyển sinh; dùng chiêu cứu nguy hoặc Khí Liệu Thuật (phím V) khi máu dưới ngưỡng nguy hiểm (< 30%) mà thuốc đang hồi.
2. **Chiến đấu**: Bạn tự di chuyển và chọn quái; thao tác bấm tay luôn được ưu tiên (nhường 0,3 giây). Auto giữ toggle/buff liên tục kể cả ngoài trận, tuân thủ luật để dành cho chiêu hồi chiêu ≥ 60 giây, đi trọn chuỗi chiêu (Võ Tông), giữ nộ (Thánh Chiến), rải độc (Cổ Sư), bấm phím V mật tịch giang hồ hợp lý và hỗ trợ đồng đội trong co-op. Không bao giờ tự di chuyển hay đổi mục tiêu.
3. **Treo máy**: Đặt điểm neo tại vị trí bật (mặc định bán kính 20 m). Tự chọn quái trong vùng neo, áp sát/giữ tầm, tự nhặt đồ trong vùng neo, và rút về neo rồi tự tắt nếu hết thuốc sinh lực khi máu nguy hiểm.

Khi có vật cản, Auto tìm đường vòng và tránh lướt thẳng vào vật cản. Nếu không tìm được đường vào tầm hoặc nhân vật di chuyển dưới 0,5 m trong 2 giây, Auto bỏ qua quái, vật phẩm hoặc lệnh quay về neo đó trong 10 giây. Nếu đang rút lui vì máu nguy hiểm và hết thuốc mà bị kẹt, Auto tắt ngay. Xem lý do và tọa độ trong **F7 → Thống kê → Nhật ký Auto**.

## Chế độ khi treo máy

Khi đang ở mức **Treo máy**, bảng trạng thái Auto hiện dưới ô nhiệm vụ. Ô chọn trên cùng có các chế độ sau (trong **F7 → Cơ bản** cũng có ô này):

- **Luyện tại chỗ**: đánh quanh điểm bật Auto.
- **Tự làm Sư Môn**: tự nhận, đi tới bãi quái, đánh, về trả và nhận thưởng mốc, lặp lại. Có thể bật bằng nút **Tự làm** ở ô nhiệm vụ. Mặc định Auto nhận việc quét quái thường và không chủ động đánh Tinh Anh giữa chừng (chỉ tự vệ khi quanh đó hết quái thường); muốn săn boss thì chọn "Ưu tiên boss". Auto không đi mua thuốc: hết thuốc thì nghỉ hồi máu. Auto dừng kèm lý do khi 3 nhiệm vụ liên tiếp quá sức, hoặc nghỉ mãi không hồi máu.
- **Tự làm Dã Tẩu** tự nhận hoặc làm tiếp nhiệm vụ đang có. Nếu trong túi đã có món cần giao, Auto về trả ngay. Nếu thiếu, Auto đi săn quái và nhặt món đó hoặc xin đồ từ NPC, sau đó về trả, nhận thưởng mốc và làm tiếp. Auto không tự hủy nhiệm vụ. Khi túi đầy hoặc không tìm được đường, Auto dừng và báo lý do. Đang làm nhiệm vụ cần món của quái nào và túi chưa có, quái đó rơi món ấy với tỷ lệ 25% (map gốc: 2,4% + May mắn; bản Godot cố ý nới). Xa Phu và đường chạy đưa tới cách quái 2 m.
- **Theo + tên đồng đội**: chạy theo và đánh cùng người đó, đi Xa Phu theo khi họ đi xa. Có thể bật bằng nút **Theo** ở khung đồng đội. Cách đánh khi theo chỉnh trong F7. Auto dừng nếu người đó rời phòng quá 60 giây.

Khi Treo máy, nhân vật thuộc phái bị khoá chiêu lúc cưỡi ngựa (mọi phái trừ Dương Môn) tự xuống ngựa khi quái ở trong 12 m, và tự lên ngựa khi đang chạy đường của nhiệm vụ hoặc đích còn xa hơn 25 m.

Mỗi lúc chỉ chạy một chế độ. Khi đang làm Sư Môn, Dã Tẩu hoặc theo đồng đội, bấm chuột phải để tạm điều khiển tay, Auto tự làm tiếp sau đó.

**Gom quái** (nút trên bảng trạng thái, hoặc trong F7): kéo nhiều quái lại rồi mới tung chiêu diện rộng. Tính năng này tắt sẵn, nhân vật đủ khỏe thì hãy bật; tắt lúc đang gom thì Auto thôi gom ngay. Số con bắt đầu thấp và tăng dần theo lượng máu còn lại sau mỗi lượt. Dù đã bật từ trước, khi theo đồng đội vẫn phải bấm nút để bật thêm cho lúc theo.

**Né vùng nguy hiểm**: Auto tránh các vùng có cảnh báo trên mặt đất. Chiêu không có cảnh báo trong dữ liệu thì không né được.

## Ba thẻ trong F7

- **Cơ bản** chỉnh ngưỡng uống thuốc, bán kính luyện cấp, nhặt đồ và tránh Tinh Anh/Boss. Mở **Nâng cao** để chọn thuốc, chiêu di chuyển và hỗ trợ đồng đội khi nhánh có hỗ trợ.
- **Kỹ năng & Combo** chỉnh riêng bộ **Luyện cấp** và **Đánh Boss**. Danh sách chỉ hiện chiêu đã học. Hai bộ dùng chung cài đặt Cơ bản.
- **Thống kê** hiển thị tài nguyên, sát thương trung bình mỗi giây trong 10 và 60 giây, tỷ lệ từng chiêu và 50 dòng nhật ký gần nhất.

## Tạo combo đánh Boss

1. Chọn **Kỹ năng & Combo → Đánh Boss**. Giữ bật **Tự chuyển** để dùng bộ này khi mục tiêu là Boss. Quái thường và Tinh Anh dùng bộ Luyện cấp. Nếu tắt tự chuyển, chọn bộ muốn dùng và bấm **Dùng bộ này cho mọi mục tiêu**.
2. Chọn chiêu tấn công đã học rồi bấm **+ Thêm chiêu** theo thứ tự muốn đánh. Võ Tông có thể dùng **La Hán Quyền → Vi Đà Quyền → Đại Tu Di Chưởng**. Dùng ▲ ▼ để đổi thứ tự hoặc **Bỏ** để xóa từng bước. Nếu bước sau cần chiêu mở đầu, hãy bỏ bước sau trước. Mỗi chiêu xuất hiện một lần trong chuỗi.
3. Chọn **Chiến đấu** rồi tự chọn Boss và di chuyển vào tầm. Trong **Treo máy**, Auto tự chọn mục tiêu và áp sát. Bỏ chọn **Né Tinh Anh / Thủ Lĩnh** nếu muốn Auto tự tìm Boss.
4. Auto lặp lại chuỗi sau bước cuối, chỉ tiến bước khi đã tung chiêu, chờ hồi chiêu và tích nộ khi cần. Chiêu cứu nguy vẫn được ưu tiên. Đổi mục tiêu, đổi bộ hay hết thời gian nối chiêu sẽ khởi động lại chuỗi. Đánh thường khi chờ hồi chiêu chỉ áp dụng trong Treo máy.

**Dùng mặc định** xóa chuỗi tự chọn của bộ đang chỉnh. Trong **Bật, tắt và ưu tiên chiêu**, mũi tên thay đổi ưu tiên tấn công mặc định. Tùy chọn **Boss / Tinh Anh** của chiêu để dành áp dụng cho cả hai loại mục tiêu, khác với chuyển bộ chỉ khi gặp Boss.

Cấu hình tự lưu theo nhân vật. Khi đọc bản lưu cũ, cả hai bộ khởi đầu với thiết lập kỹ năng cũ. **Đặt lại hai bộ** cần xác nhận và khôi phục thiết lập kỹ năng của nhánh.
