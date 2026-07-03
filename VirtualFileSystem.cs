using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;

namespace Simulate_Win11
{
    /// <summary>
    /// 虚拟文件系统。
    /// 在内存中模拟真实的文件系统结构，支持文件和文件夹的增删改查。
    /// 提供回收站机制（移动到 $Recycle.Bin 而非直接删除），
    /// 以及 JSON 序列化/反序列化以实现数据持久化。
    /// </summary>
    public class VirtualFileSystem
    {
        public const string TrashPath = "$Recycle.Bin";

        public VFSFolder Root { get; private set; }
        private VFSFolder _trashBin;

        public VirtualFileSystem()
        {
            Root = new VFSFolder("/");
            _trashBin = new VFSFolder(TrashPath) { IsHidden = true };
        }

        public VFSFolder CreateFolder(string path)
        {
            var parts = path.Trim('/').Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
            VFSFolder node = Root;
            foreach (var p in parts)
            {
                var next = node.Folders.FirstOrDefault(f => f.Name == p);
                if (next == null)
                {
                    next = node.CreateFolder(p);
                }
                node = next;
            }
            return node;
        }

        public VFSFile CreateFile(string path, string content = "")
        {
            var idx = path.LastIndexOfAny(new[] { '/', '\\' });
            string folderPath = idx >= 0 ? path.Substring(0, idx) : "/";
            string name = idx >= 0 ? path.Substring(idx + 1) : path;
            var folder = CreateFolder(folderPath);
            return folder.CreateFile(name, content);
        }

        public VFSItem GetItem(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var parts = path.Trim('/').Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
            VFSFolder node = Root;
            if (parts.Length == 0) return Root;
            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                var next = node.Children.FirstOrDefault(c => c.Name == part);
                if (next == null) return null;
                if (i == parts.Length - 1) return next;
                if (next is VFSFolder f) node = f; else return null;
            }
            return null;
        }

        public void Delete(string path)
        {
            var item = GetItem(path);
            if (item == null) return;
            if (item.Parent != null)
            {
                item.Parent.Remove(item);
            }
        }

        public void MoveToTrash(string path)
        {
            var item = GetItem(path);
            if (item == null) return;
            item.DeletedFromPath = item.Path;
            if (item.Parent != null)
                item.Parent.Remove(item);
            item.Parent = _trashBin;
            _trashBin.Children.Add(item);
        }

        public void RestoreFromTrash(VFSItem item)
        {
            if (item == null) return;
            if (item.DeletedFromPath == null) return;
            _trashBin.Remove(item);

            var parts = item.DeletedFromPath.Trim('/').Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                Root.Children.Add(item);
                item.Parent = Root;
                item.DeletedFromPath = null;
                return;
            }

            string parentPath = "/";
            if (parts.Length > 1)
            {
                var parentParts = parts.Take(parts.Length - 1).ToArray();
                parentPath = "/" + string.Join("/", parentParts);
                CreateFolder(parentPath);
            }

            var targetParent = GetItem(parentPath) as VFSFolder;
            if (targetParent == null)
            {
                Root.Children.Add(item);
                item.Parent = Root;
            }
            else
            {
                var conflictItem = targetParent.Children.FirstOrDefault(c => c.Name == item.Name);
                if (conflictItem != null)
                {
                    var baseName = Path.GetFileNameWithoutExtension(item.Name);
                    var ext = Path.GetExtension(item.Name);
                    int counter = 1;
                    string newName;
                    do
                    {
                        newName = $"{baseName} ({counter}){ext}";
                        counter++;
                    } while (targetParent.Children.Any(c => c.Name == newName));
                    item.Name = newName;
                }
                targetParent.Children.Add(item);
                item.Parent = targetParent;
            }
            item.DeletedFromPath = null;
        }

        public void EmptyTrash()
        {
            _trashBin.Children.Clear();
        }

        public List<VFSItem> GetTrashItems()
        {
            return new List<VFSItem>(_trashBin.Children);
        }

        public string SerializeToJson()
        {
            var sb = new StringBuilder();
            sb.Append('{');
            sb.Append("\"root\":");
            WriteFolder(sb, Root);
            sb.Append(',');
            sb.Append("\"trash\":");
            WriteFolder(sb, _trashBin);
            sb.Append('}');
            return sb.ToString();
        }

        public void LoadFromJson(string json)
        {
            var parser = new SimpleJsonParser(json);
            var val = parser.ParseValue();
            if (val is JsonObject obj)
            {
                if (obj.Members.ContainsKey("root") && obj.Members["root"] is JsonObject rootObj)
                {
                    Root = ParseFolder(rootObj);
                    FixParents(Root, null);
                }
                if (obj.Members.ContainsKey("trash") && obj.Members["trash"] is JsonObject trashObj)
                {
                    _trashBin = ParseFolder(trashObj);
                    _trashBin.IsHidden = true;
                    FixParents(_trashBin, null);
                }
            }
        }

        private void FixParents(VFSFolder folder, VFSFolder parent)
        {
            folder.Parent = parent;
            foreach (var child in folder.Children)
            {
                if (child is VFSFolder f)
                {
                    FixParents(f, folder);
                }
                else
                {
                    child.Parent = folder;
                }
            }
        }

        private void WriteFolder(StringBuilder sb, VFSFolder folder)
        {
            sb.Append('{');
            sb.Append("\"name\":"); WriteString(sb, folder.Name); sb.Append(',');
            sb.Append("\"type\":\"folder\"");
            if (!string.IsNullOrEmpty(folder.DeletedFromPath))
            {
                sb.Append(',');
                sb.Append("\"deletedFrom\":"); WriteString(sb, folder.DeletedFromPath);
            }
            sb.Append(','); sb.Append("\"children\":");
            sb.Append('[');
            for (int i = 0; i < folder.Children.Count; i++)
            {
                var child = folder.Children[i];
                if (child is VFSFolder f) WriteFolder(sb, f);
                else if (child is VFSFile file) WriteFile(sb, file);
                if (i < folder.Children.Count - 1) sb.Append(',');
            }
            sb.Append(']');
            sb.Append('}');
        }

        private void WriteFile(StringBuilder sb, VFSFile file)
        {
            sb.Append('{');
            sb.Append("\"name\":"); WriteString(sb, file.Name); sb.Append(',');
            sb.Append("\"type\":\"file\""); sb.Append(',');
            sb.Append("\"content\":"); WriteString(sb, file.Content ?? string.Empty);
            if (!string.IsNullOrEmpty(file.DeletedFromPath))
            {
                sb.Append(',');
                sb.Append("\"deletedFrom\":"); WriteString(sb, file.DeletedFromPath);
            }
            sb.Append('}');
        }

        private void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var ch in s ?? string.Empty)
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        sb.Append(ch);
                        break;
                }
            }
            sb.Append('"');
        }

        // Simple JSON types and parser (minimal)
        private abstract class JsonValue { }
        private class JsonObject : JsonValue { public Dictionary<string, JsonValue> Members = new Dictionary<string, JsonValue>(); }
        private class JsonArray : JsonValue { public List<JsonValue> Items = new List<JsonValue>(); }
        private class JsonString : JsonValue { public string Value; public JsonString(string v) { Value = v; } }

        private class SimpleJsonParser
        {
            private readonly string _s;
            private int _i;
            public SimpleJsonParser(string s) { _s = s ?? string.Empty; _i = 0; }
            public JsonValue ParseValue() { Skip(); if (_i >= _s.Length) return null; var c = _s[_i]; if (c == '{') return ParseObject(); if (c == '[') return ParseArray(); if (c == '"') return new JsonString(ParseString()); return null; }
            private JsonObject ParseObject() { Expect('{'); var obj = new JsonObject(); Skip(); while (_i < _s.Length && _s[_i] != '}') { var key = ParseString(); Skip(); Expect(':'); Skip(); var val = ParseValue(); obj.Members[key] = val; Skip(); if (_i < _s.Length && _s[_i] == ',') { _i++; Skip(); } }
                Expect('}'); return obj; }
            private JsonArray ParseArray() { Expect('['); var arr = new JsonArray(); Skip(); while (_i < _s.Length && _s[_i] != ']') { var v = ParseValue(); if (v != null) arr.Items.Add(v); Skip(); if (_i < _s.Length && _s[_i] == ',') { _i++; Skip(); } }
                Expect(']'); return arr; }
            private string ParseString() { Expect('"'); var sb = new StringBuilder(); while (_i < _s.Length) { var c = _s[_i++]; if (c == '"') break; if (c == '\\' && _i < _s.Length) { var esc = _s[_i++]; switch (esc) { case '"': sb.Append('"'); break; case '\\': sb.Append('\\'); break; case '/': sb.Append('/'); break; case 'b': sb.Append('\b'); break; case 'f': sb.Append('\f'); break; case 'n': sb.Append('\n'); break; case 'r': sb.Append('\r'); break; case 't': sb.Append('\t'); break; default: sb.Append(esc); break; } } else { sb.Append(c); } }
                return sb.ToString(); }
            private void Skip() { while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++; }
            private void Expect(char c) { Skip(); if (_i >= _s.Length || _s[_i] != c) throw new Exception("JSON parse error"); _i++; }
        }

        private VFSFolder ParseFolder(JsonObject obj)
        {
            var name = (obj.Members.ContainsKey("name") && obj.Members["name"] is JsonString js) ? js.Value : "/";
            var folder = new VFSFolder(name);
            if (obj.Members.ContainsKey("deletedFrom") && obj.Members["deletedFrom"] is JsonString df)
            {
                folder.DeletedFromPath = df.Value;
            }
            if (obj.Members.ContainsKey("children") && obj.Members["children"] is JsonArray arr)
            {
                foreach (var item in arr.Items)
                {
                    if (item is JsonObject childObj)
                    {
                        var type = (childObj.Members.ContainsKey("type") && childObj.Members["type"] is JsonString t) ? t.Value : "";
                        if (type == "folder")
                        {
                            var f = ParseFolder(childObj);
                            f.Parent = folder;
                            folder.Children.Add(f);
                        }
                        else if (type == "file")
                        {
                            var fname = (childObj.Members.ContainsKey("name") && childObj.Members["name"] is JsonString n) ? n.Value : "";
                            var content = (childObj.Members.ContainsKey("content") && childObj.Members["content"] is JsonString c) ? c.Value : "";
                            var file = new VFSFile(fname) { Content = content, Parent = folder };
                            if (childObj.Members.ContainsKey("deletedFrom") && childObj.Members["deletedFrom"] is JsonString fd)
                            {
                                file.DeletedFromPath = fd.Value;
                            }
                            folder.Children.Add(file);
                        }
                    }
                }
            }
            return folder;
        }
    }
}
