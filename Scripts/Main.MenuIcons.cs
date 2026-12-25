using Godot;
using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Use the same coordinate system for all the navigation icons. The caller
    // supplies the tint, including selected, disabled and high-contrast states.
    private const string MenuLine = """fill="none" stroke="#tint" stroke-width="2.7" stroke-linecap="round" stroke-linejoin="round" """;

    // Use the same mark when placing, finding and inspecting a room.
    private Texture2D FacilityIcon(FacilityDefinition d, int size)
    {
        Texture2D Category((string Icon, string Ink) mark) => HudIcon(mark.Icon, size, mark.Ink);
        return d switch
        {
            { Local: { } room } => HudIcon(room.Role switch
            {
                "Office" => "office", "Shop" => "storefront", "Café" => "cup", "Restaurant" => "dining",
                "Leisure" => "film", "Service" => "service", "Hotel" => "bed", "Residential" => "residential",
                _ => "plant"
            }, size, "8bd7ff"),
            { Shop: { } shop } => ShopIcon(shop.Icon),
            { Office: not null } => HudIcon("office", size, "9acbff"),
            { Id: "subway" } => HudIcon("subway", size, SubwayColor),
            { Id: "security-room" } => DistrictIcons.For(d.Id),
            { Service: { } service } => Category(ServiceMark(service)),
            { Leisure: { } venue } => Category(LeisureMark(venue)),
            _ when IsHousing(d) => d.Operations.Model == "Condo"
                ? HudIcon("residential", size, "b8beff") : HudIcon("home", size, "7ce4bc"),
            _ => DistrictIcons.For(d.Id)
        };
    }

    private TextureRect FacilityMark(FacilityDefinition d, int size) => new()
    {
        Name = d.Shop != null ? "Merchandise" : d.Dining != null ? "Cuisine" : "FacilityIcon",
        Texture = FacilityIcon(d, size), CustomMinimumSize = new(size, size),
        MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter,
        TextureFilter = TextureFilterEnum.Linear, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
    };

    private static string MenuGlyph(string name) => name switch
    {
        // Buildings and construction
        "globe" => $"""
            <g {MenuLine}>
              <circle cx="17" cy="17" r="14"/>
              <ellipse cx="17" cy="17" rx="6.3" ry="14"/>
              <path d="M5 10Q17 14 29 10M5 24Q17 20 29 24"/>
            </g>
            """,
        "location" => """
            <path fill="#tint" fill-rule="evenodd" d="M17 2A11 11 0 0 1 28 13C28 20 21 28 17 32C13 28 6 20 6 13A11 11 0 0 1 17 2ZM17 8A5 5 0 1 0 17 18A5 5 0 1 0 17 8Z"/>
            """,
        "district" => """
            <path fill="#tint" opacity=".58" d="M3 29V17Q3 15 5 15H9V29ZM24 29V12H29Q31 12 31 14V29Z"/>
            <path fill="#tint" d="M11 29V8Q11 6 13 6H14V4H16V2H18V4H20V6H21Q22 6 22 8V29Z"/>
            <path d="M2 30H32" stroke="#tint" stroke-width="2.3" stroke-linecap="round"/>
            <path d="M14 9V27" stroke="#fff" opacity=".4" stroke-width="1.8"/>
            """,
        "cube" => $"""
            <path fill="#tint" opacity=".22" d="M17 3 30 10 17 17 4 10Z"/>
            <path fill="#tint" opacity=".44" d="M30 10 17 17V31L30 24Z"/>
            <path {MenuLine} d="M17 3 30 10V24L17 31 4 24V10ZM4 10 17 17 30 10M17 17V31"/>
            """,
        "layers" => $"""
            <path fill="#tint" d="M15.7 2.7Q17 2 18.3 2.7L31 9.1Q33.2 10.3 31 11.5L18.3 18Q17 18.7 15.7 18L3 11.5Q.8 10.3 3 9.1Z"/>
            <path {MenuLine} d="M3.3 17.4 17 24.3 30.7 17.4M3.3 24 17 30.9 30.7 24"/>
            """,
        "office" => """
            <path fill="#tint" fill-rule="evenodd" d="M5 30V6Q5 3 8 3H26Q29 3 29 6V30H20V24H14V30Z
                M9 7H12V10H9ZM15.5 7H18.5V10H15.5ZM22 7H25V10H22Z
                M9 13H12V16H9ZM15.5 13H18.5V16H15.5ZM22 13H25V16H22Z
                M9 19H12V22H9ZM15.5 19H18.5V22H15.5ZM22 19H25V22H22Z"/>
            <path stroke="#tint" stroke-width="2.4" stroke-linecap="round" d="M3 30H31"/>
            """,
        "storefront" => $"""
            <path {MenuLine} d="M5 18V29H29V18M20 29V20H25V29"/>
            <rect x="9" y="19" width="7.5" height="6.5" rx="1.2" fill="#tint" opacity=".65"/>
            <path fill="#tint" d="M6 4H28Q29 4 29.5 5.3L32 12C32 17 25 17 25 12L23.5 7H22L23.5 12C23.5 17 18 17 18 12V7H16V12C16 17 10.5 17 10.5 12L12 7H10.5L9 12C9 17 2 17 2 12L4.5 5.3Q5 4 6 4Z"/>
            """,
        "dining" => $"""
            <path {MenuLine} d="M3.5 5V12Q3.5 16 7.5 16Q11.5 16 11.5 12V5M7.5 5V29
                M26 13H28Q32 13 32 17Q32 21 26 21M14.5 27H30"/>
            <path fill="#tint" d="M14 11H27V18Q27 24.5 20.5 24.5T14 18Z"/>
            <path stroke="#tint" stroke-width="2" fill="none" stroke-linecap="round" d="M18 7.5C16.5 5 19 5 18.5 3M23 7.5C21.5 5 24 5 23.5 3"/>
            """,
        "residential" => $"""
            <path {MenuLine} d="M13 11V4H29V29H22M2.5 20.5 11 13 19.5 20.5"/>
            <path fill="#tint" d="M5 21 11 16 17 21V30H13V24H9V30H5ZM17 8H20V11H17ZM22.5 8H25.5V11H22.5ZM22.5 14H25.5V17H22.5ZM22.5 20H25.5V23H22.5Z"/>
            """,
        "home" => $"""
            <path {MenuLine} d="M2.5 16 17 3 31.5 16"/>
            <path fill="#tint" d="M6 16.3 17 6.7 28 16.3V28Q28 30 26 30H20V20H14V30H8Q6 30 6 28Z"/>
            """,
        "bed" => $"""
            <path {MenuLine} d="M5 18V9Q5 6 8 6H26Q29 6 29 9V18M5 24V28M29 24V28"/>
            <g fill="#tint">
              <rect x="8" y="10" width="8" height="5" rx="1.7" opacity=".75"/>
              <rect x="18" y="10" width="8" height="5" rx="1.7" opacity=".75"/>
              <rect x="2" y="16.5" width="30" height="8" rx="2.7"/>
            </g>
            """,
        "bolt" => """
            <path fill="#tint" d="M17 2.5H24Q26 2.5 25 4.5L19 14H26Q28 14 26.6 16L12 31.5Q10 33 10.6 30.2L14 19.5H7.5Q5.5 19.5 6.5 17.5L15 4Q15.8 2.5 17 2.5Z"/>
            """,
        "plant" => $"""
            <path {MenuLine} d="M17 21V15Q17 11 11 8M17 20Q17 15 24 12"/>
            <path fill="#tint" d="M3 3C11 2.5 18 4 16.5 13.4C8 15 3 10 3 3ZM18.5 16C18.5 8 24 6 31 7C30.3 14.5 26 17.5 18.5 16Z
                M8 19.5H26V22.5H8ZM10 24H24L22.5 29Q22 31 20 31H14Q12 31 11.5 29Z"/>
            """,
        "hammer" => """
            <g transform="rotate(42 17 17)">
              <rect x="14" y="12" width="6" height="23" rx="2.3" fill="#f3a955"/>
              <rect x="15" y="15" width="1.7" height="16" rx=".8" fill="#ffda87"/>
              <rect x="5" y="3" width="24" height="11" rx="2" fill="#93bde6"/>
              <rect x="5" y="3" width="4.5" height="11" rx="1.5" fill="#d2edff"/>
              <rect x="24.5" y="3" width="4.5" height="11" rx="1.5" fill="#d2edff"/>
              <rect x="10" y="4" width="14" height="3" rx="1" fill="#c6e6ff"/>
            </g>
            """,

        // Transit
        "lift" => $"""
            <path {MenuLine} d="M8 5H14M20 5H26M17 9V29"/>
            <rect x="3.5" y="9" width="27" height="21" rx="2.8" {MenuLine}/>
            <path d="M7.3 18.5 10.3 15 13.3 18.5M10.3 15V24M20.7 20.5 23.7 24 26.7 20.5M23.7 24V15"
                  fill="none" stroke="#tint" stroke-width="2.2" stroke-linejoin="round" stroke-linecap="round"/>
            """,
        "stairs" => $"""
            <path {MenuLine} d="M2.5 29H10V22H17V15H24V8H31M4 16 16 4M8 4H16V12"/>
            """,
        "escalator" => $"""
            <circle cx="11" cy="7" r="3" fill="#tint"/>
            <path {MenuLine} d="M11 13V20M4 21H10L22 9H29Q33 9 32 13Q31.6 16 29 16H25L13 28H4Q1 28 1.8 24Q2 21 4 21ZM22 29 30 21M23 21H30V28"/>
            """,
        "subway" => $"""
            <rect x="5" y="3" width="24" height="22" rx="5" fill="#tint"/>
            <rect x="8.5" y="8.5" width="17" height="8" rx="1.5" fill="#102235"/>
            <path d="M17 8V17" stroke="#tint" stroke-width="1.8"/>
            <path {MenuLine} d="M12 24 6 31M22 24 28 31M9 29H25"/>
            <g fill="#102235"><circle cx="10.5" cy="20.5" r="1.7"/><circle cx="23.5" cy="20.5" r="1.7"/></g>
            <path d="M14 6H20" stroke="#102235" stroke-width="1.7" stroke-linecap="round"/>
            """,
        "traffic" => $"""
            <path {MenuLine} stroke-opacity=".92" d="M4 10H30L23 3M30 10L23 17M30 24H4L11 17M4 24L11 31"/>
            """,
        "bus" => $"""
            <rect x="5" y="3" width="24" height="24" rx="5" fill="#tint"/>
            <rect x="8" y="8" width="18" height="10" rx="1.5" fill="#102235"/>
            <path {MenuLine} d="M2 11V16M32 11V16M9 26V30M25 26V30"/>
            <g fill="#102235"><circle cx="10" cy="22.2" r="1.8"/><circle cx="24" cy="22.2" r="1.8"/></g>
            """,

        // People, services and amenities
        "people" => """
            <g fill="#tint">
              <circle cx="12" cy="11" r="5.6"/><circle cx="24" cy="12" r="4.6" opacity=".8"/>
              <path d="M1.5 25C1.5 15 22.5 15 22.5 25V26Q22.5 28 20.5 28H3.5Q1.5 28 1.5 26Z"/>
              <path d="M21 19C26 17.4 32.5 20 32.5 24.7V26Q32.5 27.5 31 27.5H24.5V25Q24.5 21.3 21 19Z" opacity=".8"/>
            </g>
            """,
        "service" => $"""
            <path {MenuLine} d="M3 28H31M17 7V11M14 7H20"/>
            <path fill="#tint" d="M4.2 24Q4.2 10.1 17 10.1T29.8 24Z"/>
            <path fill="none" stroke="#102235" stroke-width="2.1" stroke-linecap="round" d="M10 19Q11 15.8 14 15"/>
            """,
        "clinic" => """
            <path fill="#tint" d="M12 5Q12 3 14 3H20Q22 3 22 5V12H29Q31 12 31 14V20Q31 22 29 22H22V29Q22 31 20 31H14Q12 31 12 29V22H5Q3 22 3 20V14Q3 12 5 12H12Z"/>
            """,
        "book" => $"""
            <path fill="#tint" opacity=".3" d="M17 8Q10 4 3 6V26Q10 24 17 28Z"/>
            <path {MenuLine} d="M17 8Q10 4 3 6V26Q10 24 17 28Q24 24 31 26V6Q24 4 17 8V28"/>
            <path d="M7 12Q10 11.6 13 13M21 13Q24 11.6 27 12M7 17Q10 16.6 13 18M21 18Q24 16.6 27 17" stroke="#tint" stroke-linecap="round" stroke-width="2" fill="none"/>
            """,
        "parcel" => $"""
            <path fill="#tint" opacity=".35" d="M3 10 17 17 31 10V24L17 31 3 24Z"/>
            <path {MenuLine} d="M3 10 17 3 31 10V24L17 31 3 24ZM3 10 17 17 31 10M17 17V31M10 6.5 24 13.5V19M7 18 11 20"/>
            """,
        "cup" => $"""
            <path {MenuLine} d="M4 29H28M23 13H27Q31 13 31 17Q31 22 23 22M10 7.6C8 5 12 4.8 10.5 2.7M17 7.6C15 5 19 4.8 17.5 2.7"/>
            <path fill="#tint" d="M4 11H24V17Q24 25.7 14 25.7T4 17Z"/>
            """,
        "barbell" => """
            <g fill="#tint">
              <rect x="1" y="15" width="32" height="4" rx="2"/>
              <rect x="3" y="10" width="4" height="14" rx="1.7"/><rect x="27" y="10" width="4" height="14" rx="1.7"/>
              <rect x="8.5" y="6" width="5" height="22" rx="2"/><rect x="20.5" y="6" width="5" height="22" rx="2"/>
            </g>
            """,
        "gamepad" => """
            <path fill="#tint" d="M2 21C3 14 4 7 11 7Q14 7 17 8Q20 7 23 7C30 7 31 14 32 21Q33.7 31 26 26L21 22H13L8 26Q.3 31 2 21Z"/>
            <path d="M7 15H14M10.5 11.5V18.5" stroke="#11233a" stroke-width="2.6" stroke-linecap="round"/>
            <g fill="#11233a"><circle cx="21.5" cy="16.5" r="1.9"/><circle cx="25.5" cy="13" r="1.9"/></g>
            """,
        "sky-wheel" => $"""
            <g stroke="#tint" stroke-width="2" fill="none">
              <circle cx="17" cy="14.5" r="11"/>
              <path d="M17 3V15M6 14.5H28M9 6.5 25 22.5M9 22.5 25 6.5"/>
            </g>
            <g fill="#tint">
              <circle cx="17" cy="14.5" r="3.1"/><circle cx="17" cy="3.5" r="2.5"/>
              <circle cx="6" cy="14.5" r="2.5"/><circle cx="28" cy="14.5" r="2.5"/>
              <circle cx="9.2" cy="6.7" r="2.5"/><circle cx="24.8" cy="6.7" r="2.5"/>
              <circle cx="9.2" cy="22.3" r="2.5"/><circle cx="24.8" cy="22.3" r="2.5"/>
            </g>
            <path {MenuLine} d="M10 31 17 15 24 31M7 31H27"/>
            """,
        "film" => """
            <rect x="2.5" y="5" width="29" height="24" rx="3.5" fill="#tint"/>
            <path stroke="#102235" stroke-width="2.5" stroke-dasharray="3.6 2.6" d="M6 9H29M6 25H29"/>
            <path fill="#102235" d="M13.5 12.7Q13.5 11 15 12L22 16Q23.5 17 22 18L15 22Q13.5 23 13.5 21.3Z"/>
            """,

        // Management and common actions
        "status" => """<circle cx="17" cy="17" r="10.5" fill="#tint"/>""",
        "chart" => $"""
            <path {MenuLine} d="M3 17 11.5 9.5 17.5 13.5 29 3.5M21 3.5H29V11"/>
            <g fill="#tint">
              <rect x="4" y="21" width="6" height="10" rx="1.5" opacity=".65"/>
              <rect x="14" y="18" width="6" height="13" rx="1.5" opacity=".83"/>
              <rect x="24" y="14" width="6" height="17" rx="1.5"/>
            </g>
            """,
        "dollar" => """
            <path stroke="#tint" stroke-width="3.8" stroke-linecap="round" fill="none" d="M17 3V7M17 27V31M24 9C20 5.2 10 6.5 10 11.8C10 18.5 24 15.6 24 22.1C24 28.1 14 28.5 9.7 24.7"/>
            """,
        "wrench" => """
            <path fill="#tint" fill-rule="evenodd" d="M14 14A9 9 0 0 1 25 3L19.6 8.5 21 13 25.5 14.4 31 9A9 9 0 0 1 20 20L10 30A4.3 4.3 0 0 1 4 24ZM6 27a1.6 1.6 0 1 0 3.2 0a1.6 1.6 0 1 0-3.2 0"/>
            """,
        "edit" => """
            <path fill="#tint" d="M4 23 21 6 28 13 11 30 3 31ZM23 4 25 2Q26.5 .5 28 2L32 6Q33.5 7.5 32 9L30 11Z"/>
            <path d="M7 23 11 27" stroke="#0f2239" stroke-width="2"/>
            """,
        "upgrade" => """
            <path fill="#tint" d="M3 16Q2 14.7 3.5 13.4L15 2.9Q17 1 19 2.9L30.5 13.4Q33 16.5 29 16.5H22V27Q22 30 19 30H15Q12 30 12 27V16.5H5Q3.5 16.5 3 16Z"/>
            """,
        "trash" => $"""
            <path {MenuLine} d="M4 8H30M12 8V5Q12 3 14 3H20Q22 3 22 5V8"/>
            <path fill="#tint" d="M6.5 11H27.5L26 27Q25.7 31 22 31H12Q8.3 31 8 27Z"/>
            <path stroke="#11233a" stroke-linecap="round" stroke-width="2.2" d="M13 15 13.5 26M21 15 20.5 26"/>
            """,
        "search" => """
            <g stroke="#tint" stroke-width="3.7" fill="none" stroke-linecap="round">
              <circle cx="14" cy="14" r="10"/><path d="M21.5 21.5 30 30"/>
            </g>
            """,
        "expand" => """<path stroke="#tint" stroke-width="3.4" fill="none" stroke-linecap="round" stroke-linejoin="round" d="M13 5H5V13M21 5H29V13M5 21V29H13M21 29H29V21"/>""",
        "plus" => """<path stroke="#tint" stroke-width="4" stroke-linecap="round" d="M5 17H29M17 5V29"/>""",
        "pause" => """<g fill="#tint"><rect x="7" y="5" width="7.5" height="24" rx="2.2"/><rect x="19.5" y="5" width="7.5" height="24" rx="2.2"/></g>""",
        "play" => """<path fill="#tint" d="M8 6Q8 2.5 11.1 4.3L29 15Q32 17 29 19L11.1 29.7Q8 31.5 8 28Z"/>""",
        "fast" => """
            <path fill="#tint" d="M2 7Q2 4.8 4 6.1L16 15.5Q18 17 16 18.5L4 27.9Q2 29.2 2 27ZM17 7Q17 4.8 19 6.1L31 15.5Q33 17 31 18.5L19 27.9Q17 29.2 17 27Z"/>
            """,
        "fastest" => """
            <path fill="#tint" d="M1 9Q1 7 2.7 8.5L11 17 2.7 25.5Q1 27 1 25ZM12 9Q12 7 13.7 8.5L22 17 13.7 25.5Q12 27 12 25ZM23 9Q23 7 24.7 8.5L33 17 24.7 25.5Q23 27 23 25Z"/>
            """,

        // Home, pause and settings
        "back" => $"""<path {MenuLine} d="M30 17H4L15 6M4 17L15 28"/>""",
        "refresh" => $"""
            <path {MenuLine} d="M30 5V13H22M4 29V21H12M29 12A13 13 0 0 0 5 11M5 22A13 13 0 0 0 29 23"/>
            """,
        "recover" => $"""
            <path {MenuLine} d="M3 5V14H12M4 13A13 13 0 1 1 6 25M17 10V18L22 21"/>
            """,
        "import" => $"""<path {MenuLine} d="M4 21V27Q4 30 7 30H27Q30 30 30 27V21M17 3V22L9 14M17 22L25 14"/>""",
        "export" => $"""<path {MenuLine} d="M4 21V27Q4 30 7 30H27Q30 30 30 27V21M17 22V3L9 11M17 3L25 11"/>""",
        "folder" => """
            <path fill="#tint" opacity=".58" d="M2 27V8Q2 5 5 5H13L17 9H28Q31 9 31 12H8Q5 12 4 16Z"/>
            <path fill="#tint" d="M7 16Q7.5 14 10 14H31Q33.5 14 32.6 16.8L29.6 26.4Q29 29 26.5 29H5Q2.7 29 3.5 26.7Z"/>
            """,
        "save" => """
            <path fill-rule="evenodd" fill="#tint" d="M7 3H23L31 11V27Q31 31 27 31H7Q3 31 3 27V7Q3 3 7 3ZM10 5V13H23V5ZM10 20V28H24V20Q24 18 22 18H12Q10 18 10 20Z"/>
            <rect x="17" y="5" width="4" height="6" rx=".8" fill="#tint"/>
            """,
        "info" => """
            <circle cx="17" cy="17" r="14.8" fill="#tint"/>
            <circle cx="17" cy="10" r="2" fill="#102235"/>
            <path d="M14.5 15H17V24M14 24H20" fill="none" stroke="#102235" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"/>
            """,
        "power" => """
            <path stroke="#tint" stroke-width="3.7" fill="none" stroke-linecap="round" d="M17 3V16M10.3 7.5A12.3 12.3 0 1 0 23.7 7.5"/>
            """,
        "settings" => """
            <g stroke="#tint" fill="none">
              <circle cx="17" cy="17" r="9" stroke-width="6.5"/>
              <path d="M17 3.2V6.4M17 27.6V30.8M3.2 17H6.4M27.6 17H30.8
                 M7.2 7.2 9.5 9.5M24.5 24.5 26.8 26.8M26.8 7.2 24.5 9.5M9.5 24.5 7.2 26.8"
                 stroke-width="5.6" stroke-linecap="round"/>
            </g>
            """,
        "monitor" => $"""
            <g {MenuLine}>
              <rect x="2.5" y="4.5" width="29" height="20" rx="3"/>
              <path d="M17 25V30M10.5 30H23.5"/>
            </g>
            <rect x="6.5" y="8.5" width="21" height="12" rx="1" fill="#tint" opacity=".3"/>
            """,
        "audio" or "noise" => $"""
            <path fill="#tint" d="M4.5 11H9L16 5.5Q18 4 18 6.5V27.5Q18 30 16 28.5L9 23H4.5Q2 23 2 20.5V13.5Q2 11 4.5 11Z"/>
            <path {MenuLine} d="M22 11.5Q27 17 22 22.5M26.5 7Q35.5 17 26.5 27"/>
            """,
        "keyboard" => $"""
            <rect x="1.8" y="6" width="30.4" height="22" rx="3.5" {MenuLine}/>
            <path d="M6.5 12H29M6.5 17H29" stroke="#tint" stroke-width="2.9" stroke-dasharray="2.5 2.5"/>
            <path {MenuLine} d="M10 22.5H24"/>
            """,
        "interface" => $"""
            <path {MenuLine} d="M4 8H30M4 17H30M4 26H30"/>
            <g fill="#tint"><circle cx="11" cy="8" r="4"/><circle cx="23" cy="17" r="4"/><circle cx="14" cy="26" r="4"/></g>
            """,
        "background" => $"""
            <rect x="3" y="5" width="28" height="24" rx="3.5" {MenuLine}/>
            <circle cx="11" cy="12.5" r="3" fill="#tint"/>
            <path fill="#tint" d="M4 25 11 18 15 22 23 12 30 21V27H4Z"/>
            """,
        "cpu" => $"""
            <rect x="6" y="6" width="22" height="22" rx="4" {MenuLine}/>
            <rect x="11" y="11" width="12" height="12" rx="2" fill="#tint"/>
            <path {MenuLine} d="M11 3V6M17 3V6M23 3V6M11 28V31M17 28V31M23 28V31M3 11H6M3 17H6M3 23H6M28 11H31M28 17H31M28 23H31"/>
            """,
        _ => ""
    };
}
