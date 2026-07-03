using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Simulate_Win11
{
    /// <summary>
    /// 桌面设置持久化存储。
    /// 负责桌面图标布局、用户设置等数据的 JSON 序列化与反序列化，
    /// 保存到本地文件 desktop_layout.json 中。
    /// 包含自定义的序列化/反序列化逻辑，处理 LayoutData 的完整读写。
    /// </summary>
    public static class DesktopSettingsStore
    {
        /// <summary>获取配置文件路径（应用程序目录下的 desktop_layout.json）。</summary>
        private static string GetFilePath()
        {
            var dir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(dir, "desktop_layout.json");
        }

        /// <summary>从磁盘加载桌面布局数据。文件不存在或读取失败则返回默认数据。</summary>
        /// <returns>反序列化后的 LayoutData。</returns>
        public static LayoutData Load()
        {
            var path = GetFilePath();
            if (!File.Exists(path)) return new LayoutData();

            try
            {
                var json = File.ReadAllText(path, Encoding.UTF8);
                return Deserialize(json);
            }
            catch
            {
                return new LayoutData();
            }
        }

        /// <summary>保存桌面布局数据到磁盘。</summary>
        /// <param name="data">要持久化的 LayoutData。</param>
        public static void Save(LayoutData data)
        {
            var path = GetFilePath();
            var json = Serialize(data);
            File.WriteAllText(path, json, Encoding.UTF8);
        }

        private static string Serialize(LayoutData data)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"icons\": [");

            for (int i = 0; i < data.Icons.Count; i++)
            {
                var icon = data.Icons[i];
                sb.AppendLine("    {");
                sb.Append("      \"Title\": \""); sb.Append(Escape(icon.Title)); sb.AppendLine("\",");
                sb.Append("      \"Left\": "); sb.Append(EscapeN(icon.Left)); sb.AppendLine(",");
                sb.Append("      \"Top\": "); sb.Append(EscapeN(icon.Top)); sb.AppendLine(",");
                sb.Append("      \"IconFile\": "); sb.Append(icon.IconFile != null ? "\"" + Escape(icon.IconFile) + "\"" : "null"); sb.AppendLine();
                sb.Append("    }");
                if (i < data.Icons.Count - 1) sb.Append(",");
                sb.AppendLine();
            }

            sb.AppendLine("  ],");
            sb.Append("  \"wallpaperPath\": "); sb.Append(data.WallpaperPath != null ? "\"" + Escape(data.WallpaperPath) + "\"" : "null"); sb.AppendLine(",");
            sb.Append("  \"userName\": \""); sb.Append(Escape(data.UserName ?? "Lyra")); sb.AppendLine("\",");
            sb.Append("  \"avatarFile\": \""); sb.Append(Escape(data.AvatarFile ?? "user_00.jpg")); sb.AppendLine("\"");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static LayoutData Deserialize(string json)
        {
            var data = new LayoutData();
            int pos = 0;

            SkipTo(json, ref pos, "\"icons\"");
            SkipTo(json, ref pos, "[");

            while (pos < json.Length)
            {
                while (pos < json.Length && (json[pos] == ' ' || json[pos] == '\t' || json[pos] == '\n' || json[pos] == '\r')) pos++;
                if (pos >= json.Length) break;
                if (json[pos] == ']') { pos++; break; }

                SkipTo(json, ref pos, "{");
                if (pos >= json.Length) break;

                var icon = new IconLayoutData();

                icon.Title = ReadStringProp(json, ref pos, "Title");
                icon.Left = ReadNumberProp(json, ref pos, "Left");
                icon.Top = ReadNumberProp(json, ref pos, "Top");
                icon.IconFile = ReadStringOrNullProp(json, ref pos, "IconFile");

                data.Icons.Add(icon);

                SkipTo(json, ref pos, "}");
            }

            int wpPos = 0;
            data.WallpaperPath = ReadStringOrNullProp(json, ref wpPos, "wallpaperPath");

            var userName = ReadStringPropOrNull(json, "userName");
            if (!string.IsNullOrEmpty(userName)) data.UserName = userName;

            var avatarFile = ReadStringPropOrNull(json, "avatarFile");
            if (!string.IsNullOrEmpty(avatarFile)) data.AvatarFile = avatarFile;

            return data;
        }

        private static void SkipTo(string s, ref int pos, string target)
        {
            for (; pos < s.Length; pos++)
            {
                if (s[pos] == target[0] && pos + target.Length <= s.Length)
                {
                    bool match = true;
                    for (int i = 0; i < target.Length; i++)
                    {
                        if (s[pos + i] != target[i]) { match = false; break; }
                    }
                    if (match) { pos += target.Length; return; }
                }
            }
        }

        private static string ReadStringProp(string s, ref int pos, string name)
        {
            SkipTo(s, ref pos, "\"" + name + "\"");
            SkipTo(s, ref pos, "\"");
            int start = pos;
            while (pos < s.Length && s[pos] != '"') pos++;
            var result = s.Substring(start, pos - start);
            pos++;
            return Unescape(result);
        }

        private static double ReadNumberProp(string s, ref int pos, string name)
        {
            SkipTo(s, ref pos, "\"" + name + "\"");
            SkipWhitespace(s, ref pos);
            if (pos < s.Length && s[pos] == ':') pos++;
            SkipWhitespace(s, ref pos);
            int start = pos;
            while (pos < s.Length && (char.IsDigit(s[pos]) || s[pos] == '.' || s[pos] == '-')) pos++;
            var numStr = s.Substring(start, pos - start);
            return double.TryParse(numStr, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var val) ? val : 0;
        }

        private static string ReadStringOrNullProp(string s, ref int pos, string name)
        {
            SkipTo(s, ref pos, "\"" + name + "\"");
            SkipWhitespace(s, ref pos);
            if (pos < s.Length && s[pos] == ':') pos++;
            SkipWhitespace(s, ref pos);

            if (pos + 4 <= s.Length && s.Substring(pos, 4) == "null")
            {
                pos += 4;
                return null;
            }

            if (pos < s.Length && s[pos] == '"')
            {
                pos++;
                int start = pos;
                while (pos < s.Length && s[pos] != '"') pos++;
                var result = s.Substring(start, pos - start);
                pos++;
                return Unescape(result);
            }

            return null;
        }

        private static string ReadStringPropOrNull(string s, string name)
        {
            int pos = 0;
            return ReadStringOrNullProp(s, ref pos, name);
        }

        private static void SkipWhitespace(string s, ref int pos)
        {
            while (pos < s.Length && (s[pos] == ' ' || s[pos] == '\t' || s[pos] == '\n' || s[pos] == '\r' || s[pos] == ':')) pos++;
        }

        private static string Escape(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
        }

        private static string EscapeN(double n)
        {
            return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string Unescape(string s)
        {
            if (s == null) return null;
            return s.Replace("\\\"", "\"").Replace("\\\\", "\\").Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\t", "\t");
        }
    }

    public class LayoutData
    {
        public List<IconLayoutData> Icons { get; set; } = new List<IconLayoutData>();
        public string WallpaperPath { get; set; }
        public string UserName { get; set; } = "Lyra";
        public string AvatarFile { get; set; } = "user_00.jpg";
    }
}
