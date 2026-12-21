using System;
using System.Collections.Generic;
using System.Text;

namespace VLKT.Core;

/// <summary>
/// Snapshot chỉ gửi dòng thay đổi. Mỗi dòng snapshot "T|id|..." có khoá "T|id".
/// Host gửi so với khung mà máy khách đã xác nhận nhận được (ack); chưa có khung xác nhận thì gửi đủ.
/// Mất gói không làm hỏng gì: khung sau vẫn so với khung đã xác nhận, không so với khung vừa gửi.
/// Định dạng (trước khi nén): dòng đầu "#F" (đủ) hoặc "#D|&lt;seq gốc&gt;" (delta); delta gồm dòng mới/đổi
/// nguyên văn và "-|&lt;khoá&gt;" cho dòng bị xoá. Máy khách dựng lại khung đủ, đúng như trước khi có delta.
/// </summary>
public static class SnapshotDelta
{
    public const int HistoryFrames = 32;
    public const string FullHeader = "#F";
    public const string DeltaHeaderPrefix = "#D|";
    public const string RemovedPrefix = "-|";

    /// <summary>Khoá của dòng: hai trường đầu "T|id" (dòng không có '|' thì cả dòng là khoá).</summary>
    public static string KeyOf(string row)
    {
        int first = row.IndexOf('|');
        if (first < 0) return row;
        int second = row.IndexOf('|', first + 1);
        return second < 0 ? row : row[..second];
    }

    /// <summary>Khung đủ đã dựng: dòng theo thứ tự + tra theo khoá.</summary>
    public sealed class Frame
    {
        public readonly List<string> Rows;
        public readonly Dictionary<string, string> ByKey;

        public Frame(List<string> rows)
        {
            Rows = rows;
            ByKey = new Dictionary<string, string>(rows.Count, StringComparer.Ordinal);
            foreach (var r in rows) ByKey[KeyOf(r)] = r;
        }

        public string Payload => string.Join(";", Rows);
    }

    private static List<string> SplitRows(string payload) =>
        payload.Length == 0 ? new List<string>() : new List<string>(payload.Split(';'));

    private static void Remember(Dictionary<long, Frame> history, Queue<long> order, long seq, Frame frame)
    {
        if (history.ContainsKey(seq)) return;
        history[seq] = frame;
        order.Enqueue(seq);
        while (order.Count > HistoryFrames) history.Remove(order.Dequeue());
    }

    /// <summary>Phía host, một bộ cho mỗi máy khách.</summary>
    public sealed class Encoder
    {
        private readonly Dictionary<long, Frame> _history = new();
        private readonly Queue<long> _order = new();
        private long _ackedSeq = -1;

        /// <summary>Máy khách báo đã dựng được khung <paramref name="seq"/>.</summary>
        public void Ack(long seq)
        {
            if (seq > _ackedSeq && _history.ContainsKey(seq)) _ackedSeq = seq;
        }

        public long AckedSeq => _ackedSeq;

        public string Encode(long seq, string payload)
        {
            var frame = new Frame(SplitRows(payload));
            Remember(_history, _order, seq, frame);
            if (!_history.TryGetValue(_ackedSeq, out var baseFrame))
                return payload.Length == 0 ? FullHeader : FullHeader + ";" + payload;

            var sb = new StringBuilder(DeltaHeaderPrefix).Append(_ackedSeq);
            foreach (var row in frame.Rows)
                if (!baseFrame.ByKey.TryGetValue(KeyOf(row), out var old) || old != row)
                    sb.Append(';').Append(row);
            foreach (var key in baseFrame.ByKey.Keys)
                if (!frame.ByKey.ContainsKey(key))
                    sb.Append(';').Append(RemovedPrefix).Append(key);
            return sb.ToString();
        }
    }

    /// <summary>Phía máy khách.</summary>
    public sealed class Decoder
    {
        private readonly Dictionary<long, Frame> _history = new();
        private readonly Queue<long> _order = new();
        private long _lastSeq = -1;

        /// <summary>
        /// Dựng lại khung đủ. Trả null nếu thiếu khung gốc (không ack, chờ khung sau) hoặc khung cũ hơn khung đã áp.
        /// <paramref name="accepted"/>: khung đã dựng được và nên ack (kể cả khi cũ hơn khung đã áp).
        /// </summary>
        public string? Decode(long seq, string packet, out bool accepted)
        {
            accepted = false;
            int headerEnd = packet.IndexOf(';');
            string header = headerEnd < 0 ? packet : packet[..headerEnd];
            string body = headerEnd < 0 ? "" : packet[(headerEnd + 1)..];
            List<string> rows;
            if (header == FullHeader)
                rows = SplitRows(body);
            else if (header.StartsWith(DeltaHeaderPrefix, StringComparison.Ordinal)
                     && long.TryParse(header.AsSpan(DeltaHeaderPrefix.Length), out long baseSeq)
                     && _history.TryGetValue(baseSeq, out var baseFrame))
                rows = Apply(baseFrame, SplitRows(body));
            else
                return null;

            var frame = new Frame(rows);
            Remember(_history, _order, seq, frame);
            accepted = true;
            if (seq <= _lastSeq) return null;
            _lastSeq = seq;
            return frame.Payload;
        }

        private static List<string> Apply(Frame baseFrame, List<string> changes)
        {
            var removed = new HashSet<string>(StringComparer.Ordinal);
            var changed = new Dictionary<string, string>(StringComparer.Ordinal);
            var order = new List<string>();
            foreach (var c in changes)
            {
                if (c.StartsWith(RemovedPrefix, StringComparison.Ordinal)) { removed.Add(c[RemovedPrefix.Length..]); continue; }
                string key = KeyOf(c);
                if (!changed.ContainsKey(key)) order.Add(key);
                changed[key] = c;
            }
            var rows = new List<string>(baseFrame.Rows.Count + order.Count);
            foreach (var row in baseFrame.Rows)
            {
                string key = KeyOf(row);
                if (removed.Contains(key)) continue;
                if (changed.Remove(key, out var updated)) rows.Add(updated);
                else rows.Add(row);
            }
            foreach (var key in order)
                if (changed.TryGetValue(key, out var added)) rows.Add(added);
            return rows;
        }
    }
}
