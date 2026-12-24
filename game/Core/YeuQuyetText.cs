using System;
using System.Collections.Generic;
using System.Globalization;

namespace VLKT.Core;

/// <summary>
/// Câu thông số viết lại cho những yếu quyết mà tooltip của map gốc nói khác cách JASS chạy. Cách hoạt động giữ như map gốc,
/// chỉ chữ được sửa; câu không có ở đây lấy nguyên từ <see cref="YeuQuyetData"/>. Khóa: (B2, chỉ số, phần Cao Cấp), v = qd hoặc qo.
/// </summary>
public static class YeuQuyetText
{
    private const string NoEffect = "Không có tác dụng";
    private static readonly CultureInfo Vi = new("vi-VN");

    /// <summary>1 ô = 30 đơn vị map; bay xa của Cà Sa cộng thêm 200 đơn vị ngoài qo ô (zFf: DSc = 200 + qo × 30).</summary>
    private static string CaSaRange(int v) => (v + 200 / 30.0).ToString("0.#", Vi);

    private static readonly Dictionary<(int B2, int Index, bool CaoCap), Func<int, string>> Fixed = new()
    {
        // Phần map gốc không dùng tới: xem YeuQuyetRules.IsInert.
        [(3, 11, true)] = _ => NoEffect,
        [(11, 5, false)] = _ => NoEffect,
        [(12, 3, false)] = _ => NoEffect,
        [(12, 12, false)] = _ => NoEffect,
        [(16, 8, false)] = _ => NoEffect,
        [(18, 7, true)] = _ => NoEffect,

        // zm3: chỉ yếu quyết Cao Cấp mới bỏ mức trần 80%.
        [(2, 1, false)] = v => $"Tỉ lệ phát động chiêu thức phụ tăng thêm {v}% (tối đa 80%)",
        [(2, 1, true)] = v => $"Tỉ lệ phát động chiêu thức phụ tăng thêm {v}% (tối đa 100%)",
        [(2, 7, true)] = v => $"Phạm vi sát thương tăng thêm {v} ô, cự li bay của cà sa tăng thêm {CaSaRange(v)} ô",
        // zEm: .08 + qd%.
        [(3, 7, false)] = v => $"Giảm thời gian bị trạng thái bất lợi và tăng nội lực tối đa {v + 8}%",
        // znm: uO nhân sau khi nhát đầu đã bay.
        [(7, 1, true)] = v => $"Lực tấn công của kiếm thứ 2 và thứ 3 tăng {v}%",
        [(7, 11, true)] = v => $"Khi thi triển Tích Dương Kiếm Khí, Huyền Vũ Kiếm Trận, Bát Quái Kiếm Khí hoặc Thái Ất Tam Thanh Kiếm có tỉ lệ {v}% bỏ qua trạng thái khống chế",
        // zfeb: nhân trước mỗi nhát, kể cả nhát đầu.
        [(8, 1, false)] = v => $"Mỗi thức, kể cả thức đầu, lực tấn công tăng thêm {v}% (cộng dồn)",
        [(8, 2, true)] = v => $"Sau khi thi triển Càn Khôn Quyết, trong 4 giây chịu thêm 20% sát thương ngoại công và tăng {v}% sát thương ngoại công gây ra",
        // qcz2b: ysdc += qd không kẹp trần; zne: FE × (1 + qo%).
        [(8, 9, false)] = v => $"Giãn cách thi triển kỹ năng giảm {v} giây, tỉ lệ phát động chiêu thức phụ tăng {v}% (tối đa 100%)",
        [(8, 9, true)] = v => $"Lực tấn công kỹ năng tăng {v}%",
        // zqH: sát thương × min(trần, 1 + hệ số × phòng ngự / 100).
        [(9, 8, true)] = v => $"Bạo châm có tỉ lệ {v}% xuyên giáp: mỗi 100 điểm phòng ngự ngoại công của mục tiêu tăng 75% sát thương, tối đa gấp 3 lần",
        [(10, 9, true)] = v => $"Tỉ lệ {v}% xuyên giáp: mỗi 100 điểm phòng ngự ngoại công của kẻ địch tăng 50% sát thương, tối đa gấp 3 lần",
        [(14, 2, true)] = v => $"Tỉ lệ {v}% xuyên giáp: mỗi 100 điểm phòng ngự ngoại công của đối phương tăng 15% sát thương, tối đa gấp 2 lần",
        [(19, 2, true)] = v => $"Tấn công xuyên giáp: mỗi 100 điểm phòng ngự ngoại công của kẻ địch tăng {v}% sát thương, tối đa gấp 2 lần",
        [(10, 5, false)] = v => $"Tỉ lệ {v}% trong 3 giây sau khi bị tấn công miễn dịch chậm, choáng, hỗn loạn",
        // zcg: (30 + 3 × qo) × nội công + độc sát.
        [(12, 9, true)] = v => $"Khi tấn công gây độc sát lên kẻ địch trong 5 giây, giãn cách 5 giây. Độc sát bằng nội công x{30 + 3 * v}",
        // zB3: đọc qd nhưng chỉ khi có cờ Cao Cấp.
        [(15, 2, false)] = v => $"Tỉ lệ {v}% khiến kẻ địch bị tê liệt 2 giây (chỉ khi yếu quyết đã nâng Cao Cấp)",
        [(16, 6, true)] = v => $"Thu Nguyệt Phú khi đánh trúng kẻ địch có {v}% tăng sức mạnh bản thân bằng 30% thân pháp trong 6 giây",
        // z8m(Ab, qo%) khi múa; kNyg → zc4(10 × qo) 160 nhịp, khóa 800 nhịp.
        [(16, 8, true)] = v => $"Trong trạng thái vũ đạo giảm {v}% sát thương phải chịu. Khi bị tấn công lúc đang múa và sinh lực dưới 40%, tăng {10 * v} phòng ngự nội ngoại công trong 5 giây, giãn cách 25 giây",
        // zmS: thời gian gây sát thương cũng lấy qd.
        [(18, 7, false)] = v => $"Bản thân và đồng đội trong trận pháp tăng {v}% tốc độ xuất chiêu. Thời gian gây sát thương của trận pháp rút ngắn {v}%",
        // Od cộng thẳng qo (1 = 100%).
        [(19, 1, true)] = v => $"Tỉ lệ chính xác tăng {100 * v}%",
        // yIqu: 30 + 10 × qo, từ cấp 20 đã vượt 100.
        [(19, 3, true)] = v => $"Tỉ lệ hồi phục nộ khí khi bị tấn công tăng {10 * v}% (luôn hồi phục)",
        // zmc: phần choáng cộng vào chỉ số không ai đọc.
        [(19, 5, true)] = v => $"Tỉ lệ {v}% hóa giải trạng thái làm chậm",
    };

    public static string? For(int b2, int index, bool caoCap, int value) =>
        Fixed.TryGetValue((b2, index, caoCap), out var text) ? text(value) : null;
}
