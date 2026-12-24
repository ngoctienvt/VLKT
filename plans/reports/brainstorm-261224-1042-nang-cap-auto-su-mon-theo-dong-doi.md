# Brainstorm: nâng cấp Auto, tự làm Sư Môn, theo sau đồng đội

Ngày 24/12/2026. Trạng thái: đề xuất, chờ duyệt. Chưa sửa code, chưa chạy thử trong game; mọi nhận định "hiện trạng" lấy từ việc đọc code.

## Hợp đồng

**Kết quả mong muốn**
- Bật một lần, nhân vật tự nhận, đánh, trả Sư Môn và nhận thưởng mốc liên tục cho tới khi người chơi tắt hoặc gặp điều kiện dừng có báo lý do.
- Chọn một đồng đội, nhân vật tự chạy theo và cùng đánh, kể cả khi người đó dùng Xa Phu hoặc vào phụ bản.
- Auto tự gỡ các tình huống đang làm nó tắt: chuyển khu vực, chết, hết thuốc, kẹt đường.

**Ràng buộc**
- Không đổi số liệu chiêu, quái, thưởng.
- Auto là người chơi ảo: chỉ gửi lệnh mà người chơi cũng gửi được, host vẫn kiểm tra.
- Quyết định nằm trong `game/Core/AutoPlay`, có test đúng con số. Bản lưu cũ vẫn mở được.
- Không đặt giới hạn lượt theo ngày hoặc theo trận.

**Ngoài phạm vi**
- Chạy khi đã tắt game.
- Tự đánh phụ bản một mình, Dã Tẩu, Bang Hội, cốt truyện. Kiến trúc chừa chỗ để thêm sau.
- Mật Thất Sư Môn: chỉ có một phụ bản hoạt động cho cả phòng, tự vào sẽ ảnh hưởng đồng đội.

**Tiêu chí nghiệm thu**
- Sư Môn: 20 nhiệm vụ liên tiếp không chạm tay, đủ cả ba loại quét quái, Tinh Anh, boss; mốc được nhận ngay khi đủ.
- Sư Môn: chết, hết thuốc và mục tiêu biến mất đều có test, và đều dẫn tới hành động tiếp theo hoặc dừng kèm lý do.
- Theo sau: người dẫn chạy 5 phút qua nhiều bãi và một lần Xa Phu, người theo không mất dấu quá 15 giây.
- Hai chế độ chạy đúng ở cả host và client.
- Ba mức Auto cũ giữ nguyên hành vi; toàn bộ Core.Tests qua.

## Hiện trạng

**Dùng lại được**

| Việc | Đã có |
|---|---|
| Nhận / trả, chọn 1 trong 3, nhận mốc | `shop_slot` 123, `su_mon_pick`, `shop_slot` 125 |
| Đi tới bãi quái, về Chưởng Môn | `su_mon_go` target / master, Xa Phu 3 giây rồi tự chạy, có tìm đường qua cổng |
| Đánh, uống thuốc, combo, nhặt đồ, chống kẹt | `AutoPlayBrain` mức Treo máy |
| Chung tiến độ | Đồng đội có cùng mục tiêu, ở trong tầm chia kinh nghiệm, đều được tính; danh sách chào ưu tiên mục tiêu của đồng đội |

**Đang chặn việc tự động**

1. `AutoPlayDriver` tắt Auto khi `ZoneId` đổi. Xa Phu Sư Môn đổi khu vực từ Biện Kinh sang bản đồ lớn, nên Auto sẽ tắt ngay chuyến đầu.
2. Auto tắt khi chết và khi mở cửa sổ NPC.
3. `AutoTargetPicker` không biết loại quái (`AutoEntityInfo` thiếu `UnitTypeId`), nên sẽ đánh cả quái không thuộc nhiệm vụ.
4. `AutoTargetPicker` bỏ qua quái đang đánh người khác. Đúng khi treo máy, ngược hẳn với việc hỗ trợ đồng đội.
5. Điểm neo cố định, chưa bám theo bãi quái hoặc người.
6. Client chỉ thấy người chơi trong 135 m và không biết đồng đội đang đánh con nào.
7. Bậc Sư Môn tăng theo điểm tích lũy, không theo cấp nhân vật. Auto chạy lâu sẽ gặp mục tiêu quá sức, và hủy nhiệm vụ không làm bậc giảm.

## So sánh hướng làm

| Hướng | Dựa vào giả định | Hỏng trước khi |
|---|---|---|
| A. Thêm nhánh Sư Môn và theo sau vào `AutoPlayBrain` | Bộ não hiện tại còn chỗ cho trạng thái dài hạn | Thêm hoạt động thứ ba: luật đánh và luật nhiệm vụ lẫn vào nhau |
| **B. Lớp "Việc cần làm" đứng trên bộ não (chọn)** | Bộ não nhận được điểm neo và bộ lọc mục tiêu từ ngoài | Việc và bộ não cùng ra lệnh di chuyển; tránh bằng quy tắc một bên giữ quyền tại mỗi nhịp |
| C. Host điều khiển hộ | Host có đủ cấu hình của mọi người | Nhiều người cùng bật; mất nguyên tắc người chơi ảo |

**Better approaches:** không có hướng nào tốt hơn B. Phần khó của Sư Môn (đường đi, trả nhiệm vụ) đã có lệnh host, nên chỉ thiếu lớp điều phối.

## Thiết kế đề xuất

Giữ ba mức cũ. Ở mức Treo máy, chọn thêm **Việc**: Luyện tại chỗ (như hiện nay), Sư Môn, hoặc Theo đồng đội.

```
AutoTask (Sư Môn | Theo đồng đội | Luyện tại chỗ)
   → điểm neo + bộ lọc mục tiêu + lệnh đi/nói chuyện
      → AutoPlayBrain (sinh tồn, combo, chiêu)
         → lệnh mạng có sẵn
```

### 1. Tự làm Sư Môn

Vòng lặp: về Chưởng Môn → trả → nhận mốc → chọn → tới bãi → đánh → lặp lại. Mỗi bước đọc lại trạng thái thật nên tắt game giữa chừng vẫn làm tiếp được.

**Chọn nhiệm vụ.** Ba kiểu: Nhanh nhất (mặc định), Ưu tiên boss, Chỉ quét quái.
- Boss thưởng ×2 kinh nghiệm, cống hiến và danh vọng, nhưng chỉ chọn khi đủ sức.
- Tinh Anh thưởng bằng quét quái nhưng ít máu phải đánh hơn. Từ bậc 5: 3 con × 4 = 12 phần máu, so với khoảng 34 phần khi quét 40 con (đã tính Tinh Anh giữa chừng). Tinh Anh có giáp ×2 và công ×1,6, nên nhân vật yếu nên quét quái.
- Đo thời gian thật của từng loại rồi tự điều chỉnh, thay cho công thức sức mạnh cố định.

**Đánh.** Chỉ chủ động đánh mục tiêu nhiệm vụ, nhưng luôn đánh trả con đang đánh mình. Ưu tiên Tinh Anh nhiệm vụ. Hết quái thì chờ hồi sinh (thường 10 giây) hoặc gọi lại `su_mon_go` để sang bãi khác.

**Khi có sự cố**

| Tình huống | Xử lý |
|---|---|
| Chết | Về thành, quay lại. Chết 2 lần ở cùng mục tiêu thì hủy và chọn nhiệm vụ khác |
| Hủy 3 lần liên tiếp vì quá sức | Dừng, báo cần lên cấp hoặc nâng đồ |
| Sắp hết thuốc | Về thành mua đủ mức đã đặt, giữ lại số bạc tối thiểu. Không đủ bạc thì dừng |
| Boss rời đi | Danh sách được đổi; chọn lại. Đang làm dở thì hủy |
| Không có đường, kẹt | Thử lại một lần, rồi hủy và chọn nhiệm vụ khác |
| Người chơi tự bấm di chuyển | Tạm dừng 5 giây rồi làm tiếp |

### 2. Theo sau và tự đánh

- Chọn người dẫn từ khung tổ đội hoặc chuột phải vào nhân vật.
- **Bám theo:** giữ cách 3–6 m; bắt đầu chạy khi xa hơn 8 m để không giật tới lui. Người theo đứng lệch nhau để không chồng hình.
- **Đánh cùng, ba kiểu:** Đánh mục tiêu của người dẫn (mặc định), Đánh tự do quanh người dẫn, Chỉ theo và hỗ trợ.
- **Dây kéo:** không đuổi quái quá 15 m tính từ người dẫn. Người dẫn chạy xa hơn 20 m thì bỏ đánh và chạy theo.
- **Bảo vệ:** quái đang đánh mình hoặc người dẫn được ưu tiên trước.
- **Đi xa:** thêm lệnh host "tới chỗ đồng đội", dùng cùng Xa Phu 3 giây và tìm đường của Sư Môn. Người dẫn chết, ngắt mạng hoặc đang trên thuyền thì đứng chờ.
- **Phụ bản:** vào ải cùng tổ đội thì tiếp tục theo.
- Host gửi thêm mục tiêu đang đánh và vị trí của người dẫn trong gói trạng thái Auto có sẵn.

**Ghép hai chế độ:** người dẫn chạy Sư Môn, người theo bật "Làm Sư Môn cùng". Người theo ưu tiên nhận cùng mục tiêu; hai người cùng mục tiêu thì mỗi con quái tính cho cả hai. Khi bậc khác nhau và không có mục tiêu chung, người theo chỉ hỗ trợ đánh.

### 3. Auto thông minh hơn

- **Né vùng cảnh báo:** đọc cảnh báo mặt đất có sẵn của chiêu và phụ bản, rời vùng rồi đánh tiếp. Dùng chung, không viết riêng theo boss.
- **Gom quái** cho phái đánh lan khi máu và thuốc còn tốt.
- **Bảng trạng thái nhỏ:** đang làm gì, còn bao nhiêu con, số nhiệm vụ mỗi giờ, kinh nghiệm mỗi giờ, thuốc còn lại, nút Tạm dừng.
- **Tổng kết khi dừng:** thời gian, nhiệm vụ, kinh nghiệm, cống hiến, vật phẩm, số lần chết, lý do dừng.

## Thứ tự làm

1. **Nền móng:** lớp Việc, neo động, bộ lọc mục tiêu, không tắt khi chuyển khu vực do Auto gây ra.
2. **Sư Môn trọn vòng:** gồm chết, thuốc, quá sức, bảng trạng thái.
3. **Theo đồng đội:** bám, đánh cùng, đi xa, phụ bản, Sư Môn nhóm.
4. **Thông minh hơn:** né vùng, gom quái, tự học thời gian, tổng kết.

Mỗi phần dùng được ngay khi xong. Phần 2 và 3 độc lập, có thể đổi thứ tự.

## Rủi ro

- Đường đi: vài bãi nằm sau tường hoặc cổng. Cần chạy thử tự động qua toàn bộ mục tiêu Sư Môn thay vì chỉ thử vài bãi.
- Lệnh mới và dữ liệu mới đòi hỏi mọi người trong phòng cùng phiên bản. Cần xác nhận cách kiểm tra phiên bản khi lập kế hoạch.
- Né vùng có thể cắt chiêu đang niệm; cần luật so sánh thiệt hại.

## Câu hỏi còn mở

1. **Trả nhiệm vụ và mua thuốc từ xa?** Host hiện không kiểm tra khoảng cách tới NPC, nên về kỹ thuật Auto có thể trả nhiệm vụ và mua thuốc ngay tại bãi. Đề xuất: đi thật tới NPC, để Auto không lợi hơn người chơi tay. Đổi lại mỗi vòng tốn thêm hai chuyến Xa Phu.
2. **Mức bạc giữ lại khi mua thuốc?** Đề xuất: người chơi tự đặt; mặc định không dùng quá một nửa số bạc lúc bật Auto.
