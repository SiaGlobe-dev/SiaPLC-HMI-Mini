/* MIT License · Copyright (c) 2026 Elena Me · SiaPLC-HMI-Mini (SiaGlobe, SiaPLC) · Source: https://siaplc.ru · MANIFEST-CODE-MIT */
using System.Text.Json;
using System.Text.Json.Serialization;
using SiaPLC.FbdMini;
using SiaPLC.FbdMini.Services;

namespace SiaPLC.HmiMini;

/// <summary>
/// Статика редактора панели: web\panel-editor\**, а widgets\* — из двух корней
/// каталога: Standards\widgets (standard) и User\widgets (user). Происхождение
/// и назначение виджета определяет его фактический путь, а не поля паспорта:
/// &lt;корень&gt;\Активные\&lt;категория&gt;\&lt;подраздел&gt;\&lt;id&gt; или
/// &lt;корень&gt;\Визуальные\&lt;категория&gt;\&lt;подраздел&gt;\&lt;id&gt;.
///
/// Фронтенд просит файлы по стабильному id:
/// /panel-editor/widgets/&lt;id&gt;/widget.html — индекс widget.json обоих корней
/// перенаправляет запрос в фактическую папку, поэтому старые panel.json
/// продолжают работать после переноса виджета. Прямой относительный путь тоже
/// проверяется в обоих корнях.
/// /panel-editor/widgets-tree.json?root=standard|user — дерево выбранного корня:
/// верхний уровень Активные / Визуальные, ниже — тематические папки и виджеты.
/// </summary>
internal static class EditorStatic
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static MiniResponse Error(int status, string message) =>
        MiniResponse.Json(status, JsonSerializer.Serialize(new { ok = false, error = message }, JsonOptions));

    private static string ContentTypeFor(string file) => Path.GetExtension(file).ToLowerInvariant() switch
    {
        ".html" or ".htm" => "text/html; charset=utf-8",
        ".js" or ".mjs" => "text/javascript; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".json" => "application/json; charset=utf-8",
        ".svg" => "image/svg+xml",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".ico" => "image/x-icon",
        ".woff" => "font/woff",
        ".woff2" => "font/woff2",
        ".ttf" => "font/ttf",
        ".txt" => "text/plain; charset=utf-8",
        _ => "application/octet-stream"
    };

    private static readonly (string Id, string Title, string Folder)[] WidgetRoots =
    {
        ("standard", "Стандарт", "Standards/widgets"),
        ("user", "User", "User/widgets")
    };

    private const string ActiveBand = "Активные";
    private const string VisualBand = "Визуальные";

    /// <summary>GET|HEAD /panel-editor/... — страница редактора, её скрипты, стили и виджеты.</summary>
    public static MiniResponse? TryServe(string editorRoot, string method, string path, string query = "")
    {
        var isEditor = path.Equals("/panel-editor", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/panel-editor/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/panel-editor/", StringComparison.OrdinalIgnoreCase);
        if (!isEditor)
        {
            return null;
        }

        if (method is not ("GET" or "HEAD"))
        {
            return Error(405, "Нужен GET");
        }

        var relative = path.StartsWith("/panel-editor/", StringComparison.OrdinalIgnoreCase)
            ? path["/panel-editor/".Length..]
            : string.Empty;
        if (relative.Length == 0)
        {
            relative = "panel-editor.html";
        }

        relative = relative.Replace('\\', '/').TrimStart('/');
        if (relative.Contains(".."))
        {
            return Error(403, "путь вне редактора");
        }

        // Справочник экранов — общие данные, а не файл редактора: отдаём его
        // по адресу /panel-editor/screen-presets.json из Standards.
        if (relative.Equals("screen-presets.json", StringComparison.OrdinalIgnoreCase))
        {
            var presets = Path.Combine(editorRoot, "Standards", "screen_presets.json");
            if (!File.Exists(presets))
            {
                return Error(404, "нет справочника экранов: Standards\\screen_presets.json");
            }

            return MiniResponse.File(ContentTypeFor(presets), File.ReadAllBytes(presets));
        }

        // Дерево выбранного корня: два обязательных верхних узла Активные /
        // Визуальные и фактические тематические папки внутри них.
        if (relative.Equals("widgets-tree.json", StringComparison.OrdinalIgnoreCase))
        {
            var rootId = QueryValue(query, "root").ToLowerInvariant();
            if (rootId.Length == 0)
            {
                rootId = "standard";
            }

            if (!WidgetRoots.Any(item => item.Id == rootId))
            {
                return Error(400, "неизвестный корень каталога: " + rootId + " (standard|user)");
            }

            return WidgetTree(editorRoot, rootId);
        }

        // Эталон виджетов: по нему палитра ставит метку «Стандарт» на прошедших
        // приёмку. Файл общий для студии, поэтому отдаём его по адресу редактора.
        if (relative.Equals("widget-standard.json", StringComparison.OrdinalIgnoreCase))
        {
            var standard = Path.Combine(editorRoot, "Standards", "widgets", "STANDARD.json");
            if (!File.Exists(standard))
            {
                return Error(404, "нет эталона виджетов: Standards\\widgets\\STANDARD.json");
            }

            return MiniResponse.File(ContentTypeFor(standard), File.ReadAllBytes(standard));
        }

        // Редактор просит widgets\<id>\...; файл ищется по widget.json в обоих корнях.
        // Языки, флаги и общий i18n.js — из web\: страницы редактора и пульта
        // тоже должны видеть те же пакеты, что и основной редактор.
        string root;
        var widgetsRequest = false;
        var widgetRelative = "";
        if (relative.StartsWith("widgets/", StringComparison.OrdinalIgnoreCase))
        {
            root = Path.Combine(editorRoot, "Standards", "widgets");
            widgetRelative = relative["widgets/".Length..];
            relative = widgetRelative;
            widgetsRequest = true;
        }
        else if (relative.Equals("i18n.js", StringComparison.OrdinalIgnoreCase)
            || relative.StartsWith("lang/", StringComparison.OrdinalIgnoreCase)
            || relative.StartsWith("flags/", StringComparison.OrdinalIgnoreCase))
        {
            root = Path.Combine(editorRoot, "web");
        }
        else
        {
            root = Path.Combine(editorRoot, "web", "panel-editor");
        }

        var rootFull = Path.GetFullPath(root);
        var full = widgetsRequest
            ? ResolveWidgetAsset(editorRoot, widgetRelative)
            : ResolveInside(rootFull, relative);
        if (full is null && !widgetsRequest)
        {
            return Error(403, "путь вне редактора");
        }

        if (full is null && widgetsRequest)
        {
            return Error(404, "нет файла виджета: " + widgetRelative);
        }

        // Живой предпросмотр использует тот же hmi-audience.css, что и пульт.
        // В опубликованной программе файл лежит рядом (Link в csproj); при
        // запуске из исходников берём общий файл FBD, чтобы не держать копию.
        if (!File.Exists(full) && relative.Equals("hmi-audience.css", StringComparison.OrdinalIgnoreCase))
        {
            var shared = Path.GetFullPath(Path.Combine(editorRoot, "..", "SiaPLC-FBD-Mini", "web", "hmi", "hmi-audience.css"));
            if (File.Exists(shared))
            {
                full = shared;
            }
        }

        if (!File.Exists(full))
        {
            return Error(404, "нет файла: " + relative);
        }

        // Тема редактора должна быть в HTML до первой отрисовки. Раньше здесь
        // был жёсткий qubit-11, а theme.js применял LUMA только после async /api/theme.
        if (relative.Equals("panel-editor.html", StringComparison.OrdinalIgnoreCase))
        {
            var html = File.ReadAllText(full, System.Text.Encoding.UTF8);
            var currentTheme = ThemeManager.Current.Id;
            // Размер шрифта оболочки — тот же BaseFontSize ядра, что у селекторов шапки.
            // Значение подставляется до первой отрисовки, чтобы страница не мигала мелким кеглем.
            double baseFont = SiaGlobe.UI.Kit.Theming.SiaFontRoles.Body(
                KitUi.Runtime?.State.FontSize ?? UiSettingsStore.Current.FontSize);
            string baseFontText = baseFont.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            html = html.Replace("{{HMI_THEME}}", System.Net.WebUtility.HtmlEncode(currentTheme));
            html = html.Replace("{{HMI_UI_FONT}}", baseFontText);
            return MiniResponse.File(ContentTypeFor(full), System.Text.Encoding.UTF8.GetBytes(html));
        }
        return MiniResponse.File(ContentTypeFor(full), File.ReadAllBytes(full));
    }

    private static string? ResolveInside(string rootFull, string relative)
    {
        try
        {
            var full = Path.GetFullPath(Path.Combine(rootFull, relative.Replace('/', Path.DirectorySeparatorChar)));
            var guard = rootFull.EndsWith(Path.DirectorySeparatorChar)
                ? rootFull
                : rootFull + Path.DirectorySeparatorChar;
            return full.StartsWith(guard, StringComparison.OrdinalIgnoreCase) ? full : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool IsServicePath(string relativePath)
    {
        foreach (var part in relativePath.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.StartsWith("_", StringComparison.Ordinal) || part.StartsWith(".", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string ReadString(JsonElement obj, string name)
    {
        if (!obj.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return string.Empty;
        }

        return (value.GetString() ?? string.Empty).Trim();
    }

    private static string ReadStringOr(JsonElement obj, string name, string fallback)
    {
        var value = ReadString(obj, name);
        return value.Length > 0 ? value : fallback;
    }

    private static string QueryValue(string query, string name)
    {
        try
        {
            foreach (var pair in (query ?? "").TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var index = pair.IndexOf('=');
                if (index <= 0 || !pair[..index].Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return Uri.UnescapeDataString(pair[(index + 1)..]).Trim();
            }
        }
        catch (Exception)
        {
            // битая строка запроса равносильна отсутствию параметра
        }

        return "";
    }

    private static string RootDirectory(string editorRoot, string folder) =>
        Path.GetFullPath(Path.Combine(editorRoot, folder.Replace('/', Path.DirectorySeparatorChar)));

    /// <summary>Прямой относительный путь силён в обоих корнях; иначе стабильный id.</summary>
    private static string? ResolveWidgetAsset(string editorRoot, string relative)
    {
        foreach (var rootInfo in WidgetRoots)
        {
            var rootFull = RootDirectory(editorRoot, rootInfo.Folder);
            if (!Directory.Exists(rootFull))
            {
                continue;
            }

            var direct = ResolveInside(rootFull, relative);
            if (direct is not null && File.Exists(direct))
            {
                return direct;
            }
        }

        var byId = ResolveWidgetById(editorRoot, relative);
        return byId is not null && File.Exists(byId) ? byId : null;
    }

    /// <summary>Индекс widget.json (id → абсолютная папка) по обоим корням каталога.</summary>
    private static Dictionary<string, string> WidgetIndex(string editorRoot)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                MatchCasing = MatchCasing.CaseInsensitive
            };
            foreach (var rootInfo in WidgetRoots)
            {
                var rootFull = RootDirectory(editorRoot, rootInfo.Folder);
                if (!Directory.Exists(rootFull))
                {
                    continue;
                }

                foreach (var manifest in Directory.EnumerateFiles(rootFull, "widget.json", options))
                {
                    var folder = Path.GetDirectoryName(manifest);
                    if (folder is null)
                    {
                        continue;
                    }

                    var relativeFolder = Path.GetRelativePath(rootFull, folder).Replace('\\', '/');
                    if (IsServicePath(relativeFolder))
                    {
                        continue;
                    }

                    try
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(manifest));
                        if (doc.RootElement.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }

                        var id = ReadString(doc.RootElement, "id");
                        if (id.Length == 0 || map.ContainsKey(id))
                        {
                            continue;
                        }

                        // Первый корень в WidgetRoots — стандартный: его id приоритетнее.
                        map[id] = Path.GetFullPath(folder);
                    }
                    catch (Exception)
                    {
                        // битый widget.json не должен ронять весь каталог
                    }
                }
            }
        }
        catch (Exception)
        {
            // каталога нет или он недоступен — остаётся пустой индекс
        }

        return map;
    }

    private static string? ResolveWidgetById(string editorRoot, string relative)
    {
        var slash = relative.IndexOf('/');
        if (slash <= 0 || slash >= relative.Length - 1)
        {
            return null;
        }

        var id = relative[..slash];
        var rest = relative[(slash + 1)..];
        if (!WidgetIndex(editorRoot).TryGetValue(id, out var folder))
        {
            return null;
        }

        return ResolveInside(folder, rest);
    }

    private sealed class CatalogNode
    {
        public string Title { get; set; } = "";
        public string Path { get; set; } = "";
        public string Hint { get; set; } = "";
        [JsonIgnore] public int Order { get; set; } = 1000;
        public int Count { get; set; }
        public bool KeepEmpty { get; set; }
        public List<CatalogNode> Children { get; set; } = new();
        public List<WidgetLeaf> Widgets { get; set; } = new();
    }

    private sealed class WidgetLeaf
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Band { get; set; } = "visual";
        public string Dir { get; set; } = "";
        public string Path { get; set; } = "";
        public string Status { get; set; } = "";
        public JsonElement? Params { get; set; }
    }

    private static void LoadNodeMeta(string widgetsRoot, CatalogNode node)
    {
        var title = node.Path;
        var slash = title.LastIndexOf('/');
        if (slash >= 0)
        {
            title = title[(slash + 1)..];
        }

        node.Title = title;
        try
        {
            var meta = Path.Combine(widgetsRoot, node.Path.Replace('/', Path.DirectorySeparatorChar), "_meta.json");
            if (!File.Exists(meta))
            {
                return;
            }

            using var doc = JsonDocument.Parse(File.ReadAllText(meta));
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            // Имя раздела — всегда имя фактической папки. _meta.json хранит
            // только подсказку/порядок; после переименования папки в Проводнике
            // старый title не должен перекрывать новое имя.
            node.Hint = ReadString(root, "hint");
            if (root.TryGetProperty("order", out var order) && order.ValueKind == JsonValueKind.Number
                && order.TryGetInt32(out var number))
            {
                node.Order = number;
            }
        }
        catch (Exception)
        {
            // без _meta.json раздел называется именем папки
        }
    }

    private static int CompareNodes(CatalogNode a, CatalogNode b)
    {
        var byOrder = a.Order.CompareTo(b.Order);
        return byOrder != 0 ? byOrder : StringComparer.CurrentCultureIgnoreCase.Compare(a.Title, b.Title);
    }

    private static int CountAndSort(CatalogNode node)
    {
        node.Children.Sort(CompareNodes);
        node.Widgets.Sort((a, b) => StringComparer.CurrentCultureIgnoreCase.Compare(a.Name, b.Name));
        var count = node.Widgets.Count;
        foreach (var child in node.Children)
        {
            count += CountAndSort(child);
        }

        node.Count = count;
        return count;
    }

    /// <summary>GET /panel-editor/widgets-tree.json?root=standard|user — дерево фактических папок выбранного корня.</summary>
    private static MiniResponse WidgetTree(string editorRoot, string rootId)
    {
        try
        {
            var rootInfo = WidgetRoots.First(item => item.Id == rootId);
            var widgetsRoot = RootDirectory(editorRoot, rootInfo.Folder);
            var root = new CatalogNode();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var total = 0;

            // Верхний уровень выбранного корня всегда состоит из двух папок,
            // включая пустой User\widgets\Активные.
            foreach (var (title, fallbackOrder) in new[] { (ActiveBand, 10), (VisualBand, 20) })
            {
                var bandNode = new CatalogNode { Path = title, Title = title, Order = fallbackOrder, KeepEmpty = true };
                LoadNodeMeta(widgetsRoot, bandNode);
                if (bandNode.Order == 1000)
                {
                    bandNode.Order = fallbackOrder;
                }

                root.Children.Add(bandNode);
            }

            if (Directory.Exists(widgetsRoot))
            {
                var options = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = true,
                    MatchCasing = MatchCasing.CaseInsensitive
                };
                foreach (var manifest in Directory.EnumerateFiles(widgetsRoot, "widget.json", options))
                {
                    var folder = Path.GetDirectoryName(manifest);
                    if (folder is null)
                    {
                        continue;
                    }

                    var relativeFolder = Path.GetRelativePath(widgetsRoot, folder).Replace('\\', '/');
                    if (IsServicePath(relativeFolder))
                    {
                        continue;
                    }

                    var parts = relativeFolder.Split('/', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 2 || (parts[0] != ActiveBand && parts[0] != VisualBand))
                    {
                        continue; // виджеты живут только внутри обязательных папок Активные / Визуальные
                    }

                    var band = parts[0] == ActiveBand ? "active" : "visual";
                    WidgetLeaf leaf;
                    try
                    {
                        using var doc = JsonDocument.Parse(File.ReadAllText(manifest));
                        if (doc.RootElement.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }

                        var id = ReadString(doc.RootElement, "id");
                        if (id.Length == 0 || !seen.Add(id))
                        {
                            continue; // дубль id в дерево не попадает
                        }

                        JsonElement? widgetParams = null;
                        if (doc.RootElement.TryGetProperty("params", out var paramsEl)
                            && paramsEl.ValueKind == JsonValueKind.Object)
                        {
                            widgetParams = paramsEl.Clone();
                        }

                        leaf = new WidgetLeaf
                        {
                            Id = id,
                            Name = ReadStringOr(doc.RootElement, "name", id),
                            Band = band,
                            Dir = "widgets/" + id,
                            Path = relativeFolder,
                            Status = ReadString(doc.RootElement, "status"),
                            Params = widgetParams
                        };
                    }
                    catch (Exception)
                    {
                        continue;
                    }

                    // Папка самого виджета — лист; разделы и подразделы — его родители.
                    var node = root;
                    for (var i = 0; i < parts.Length - 1; i++)
                    {
                        var nodePath = string.Join("/", parts, 0, i + 1);
                        var child = node.Children.FirstOrDefault(c => c.Path == nodePath);
                        if (child is null)
                        {
                            child = new CatalogNode { Path = nodePath, Title = parts[i] };
                            LoadNodeMeta(widgetsRoot, child);
                            node.Children.Add(child);
                        }

                        node = child;
                    }

                    node.Widgets.Add(leaf);
                    total++;
                }
            }

            CountAndSort(root);
            var payload = new
            {
                ok = true,
                root = rootId,
                rootTitle = rootInfo.Title,
                rootDir = rootInfo.Folder,
                count = total,
                tree = root.Children
            };
            return MiniResponse.Json(JsonSerializer.Serialize(payload, JsonOptions));
        }
        catch (Exception ex)
        {
            return Error(500, "не удалось построить дерево виджетов: " + ex.Message);
        }
    }
}
