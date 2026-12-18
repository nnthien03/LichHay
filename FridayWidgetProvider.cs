using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;
using System;
using System.Globalization;

namespace LichHay {
    [BroadcastReceiver(Label = "Lịch Hay - Đếm ngược & Đồng hồ", Exported = true)]
    [IntentFilter(new string[] { "android.appwidget.action.APPWIDGET_UPDATE", "com.lichhay.ACTION_AUTO_TICK" })]
    [MetaData("android.appwidget.provider", Resource = "@xml/widget_info")]
    public class FridayWidgetProvider : AppWidgetProvider {
        public override void OnReceive(Context? context, Intent? intent) {
            base.OnReceive(context, intent);
            if (context != null && intent?.Action == "com.lichhay.ACTION_AUTO_TICK") {
                UpdateAllWidgets(context);
                ScheduleNextUpdate(context);
            }
        }

        public override void OnUpdate(Context? context, AppWidgetManager? appWidgetManager, int[]? appWidgetIds) {
            if (context == null || appWidgetManager == null || appWidgetIds == null) return;
            foreach (int id in appWidgetIds) UpdateAppWidget(context, appWidgetManager, id);
            ScheduleNextUpdate(context);
        }

        public static void ScheduleNextUpdate(Context context) {
            var am = context.GetSystemService(Context.AlarmService) as AlarmManager;
            var pi = PendingIntent.GetBroadcast(context, 1001, new Intent(context, typeof(FridayWidgetProvider)).SetAction("com.lichhay.ACTION_AUTO_TICK"), PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
            if (am != null && pi != null) am.Set(AlarmType.ElapsedRealtime, SystemClock.ElapsedRealtime() + 15 * 60 * 1000, pi);
        }

        public static void UpdateAllWidgets(Context context) {
            var mgr = AppWidgetManager.GetInstance(context);
            var ids = mgr?.GetAppWidgetIds(new ComponentName(context, Java.Lang.Class.FromType(typeof(FridayWidgetProvider))));
            if (mgr != null && ids != null) foreach (int id in ids) UpdateAppWidget(context, mgr, id);
        }

        public static void UpdateAppWidget(Context context, AppWidgetManager mgr, int id) {
            var views = new RemoteViews(context.PackageName, Resource.Layout.widget_countdown);
            var prefs = context.GetSharedPreferences("WidgetPrefs", FileCreationMode.Private);
            string? sim = prefs?.GetString("SimTime", "");
            DateTime now = !string.IsNullOrEmpty(sim) && DateTime.TryParse(sim, out DateTime ps) ? ps : DateTime.Now;
            int h = Math.Max(1, (int)Math.Ceiling((now.Date.AddDays(1) - now).TotalHours));
            var pi = PendingIntent.GetActivity(context, 0, new Intent(context, typeof(MainActivity)), PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
            views.SetOnClickPendingIntent(Resource.Id.widget_container, pi);
            string[] thuNgan = { "CN", "Th 2", "Th 3", "Th 4", "Th 5", "Th 6", "Th 7" };
            views.SetTextViewText(Resource.Id.txt_date_info, $"{thuNgan[(int)now.DayOfWeek]}, {now:dd/MM} (Âm: {GetLunarShort(now)})");
            var st = GetWidgetState(now, h);
            string hexBg = prefs?.GetString("BgColor", "#DCEAFB") ?? "#DCEAFB";
            int alphaPct = prefs?.GetInt("BgAlpha", 85) ?? 85;
            int radDp = prefs?.GetInt("BgRadius", 26) ?? 26;
            string txtHex = prefs?.GetString("TextColor", "AUTO") ?? "AUTO";
            Color rawC; try { rawC = Color.ParseColor(hexBg); } catch { rawC = Color.ParseColor("#DCEAFB"); }
            int alphaByte = (int)(Math.Clamp(alphaPct, 15, 100) * 255 / 100.0);
            Color cBg = Color.Argb(alphaByte, rawC.R, rawC.G, rawC.B);
            bool isDark = ((0.299 * rawC.R + 0.587 * rawC.G + 0.114 * rawC.B) / 255.0) < 0.45 && alphaPct > 45;
            views.SetImageViewBitmap(Resource.Id.img_widget_bg, DrawCleanBg(context, cBg, radDp, st.bg, ref isDark));
            Color mainTxt = txtHex == "AUTO" ? (isDark ? Color.White : Color.ParseColor("#0F172A")) : Color.ParseColor(txtHex);
            Color subTxt = txtHex == "AUTO" ? (isDark ? Color.ParseColor("#CBD5E1") : Color.ParseColor("#334155")) : Color.Argb(215, mainTxt.R, mainTxt.G, mainTxt.B);
            views.SetTextColor(Resource.Id.digital_clock, mainTxt);
            views.SetTextColor(Resource.Id.digital_sec, txtHex == "AUTO" ? (isDark ? Color.ParseColor("#7DD3FC") : Color.ParseColor("#2563EB")) : mainTxt);
            views.SetTextColor(Resource.Id.txt_countdown, mainTxt);
            views.SetTextColor(Resource.Id.txt_date_info, subTxt);
            views.SetTextViewText(Resource.Id.txt_countdown, st.msg);
            Bitmap? moodBmp = CropAndCleanMood(context, st.sheet, st.rows, st.cols, st.idx);
            if (moodBmp != null) views.SetImageViewBitmap(Resource.Id.img_daily_mood, moodBmp);
            mgr.UpdateAppWidget(id, views);
        }
        public static (string msg, string sheet, int rows, int cols, int idx, string? bg) GetWidgetState(DateTime now, int h) {
            var hol = GetHolidayInfo(now);
            if (hol != null) return (hol.Value.todayMsg, "grid_le", 2, 3, hol.Value.idx, hol.Value.bg);

            var tom = GetHolidayInfo(now.AddDays(1));
            if (tom != null) return ($"Mai là lễ {tom.Value.name} rồi! Còn {h} tiếng!", "grid_tuan", 2, 4, 4, null);

            int m = now.Hour * 60 + now.Minute;

            if (m >= 1350 || m < 360)
                return ("Khuya rồi, đi ngủ sớm giữ sức khỏe nha!", "grid_gio", 2, 3, 5, null);

            if (now.DayOfWeek == DayOfWeek.Sunday)
                return m >= 1080
                    ? ($"Mai là Thứ 2 rồi... Còn {h} tiếng nữa thôi!", "grid_gio", 2, 3, 4, null)
                    : ($"Thư giãn đi chơi thôi! Còn {h} tiếng hết Chủ Nhật", "di_choi", 1, 1, 0, null);

            if (m >= 360 && m < 480)
                return ($"Chào buổi sáng! Còn {h} tiếng nữa hết ngày", "grid_gio", 2, 3, 0, null);

            if (m >= 480 && m <= 510)
                return ("8h vô làm rồi! Tập trung chiến đấu thôi!", "di_lam", 1, 1, 0, null);

            if (m >= 690 && m < 720)
                return ("11h30 rồi, gần tới giờ trưa đói bụng quá...", "grid_trua", 2, 2, 0, null);

            if (m >= 720 && m < 750)
                return ("12h rồi! Đi ăn cơm thôi nạp năng lượng!", "grid_trua", 2, 2, 1, null);

            if (m >= 750 && m < 795)
                return ("12h30 chuẩn bị ngủ trưa chút lấy sức nào", "grid_trua", 2, 2, 2, null);

            if (m >= 795 && m <= 825)
                return ("13h15 rồi! Làm tiếp thôi chiều nay cố lên!", "grid_tuan", 2, 4, 2, null);

            if (m >= 1020 && m < 1050)
                return ("17h rồi! Sắp tới giờ tan làm/tan học rồi!", "grid_trua", 2, 2, 3, null);

            if (m >= 1050 && m <= 1110)
                return ("Tan làm rồi! Vươn vai xả hơi thôi nào!", "grid_gio", 2, 3, 1, null);

            return now.DayOfWeek switch {
                DayOfWeek.Monday => ($"Còn {h} tiếng nữa là hết Thứ 2 rồi!", "grid_tuan", 2, 4, 0, null),
                DayOfWeek.Tuesday => ($"Mai là giữa tuần rồi! Cố lên còn {h} tiếng!", "grid_tuan", 2, 4, 1, null),
                DayOfWeek.Wednesday => ($"Sắp hết một ngày rồi, còn {h} tiếng nữa...", "grid_tuan", 2, 4, 2, null),
                DayOfWeek.Thursday => ($"Còn {h} tiếng tới Thứ 6, mốt là Thứ 7!", "grid_tuan", 2, 4, 3, null),
                DayOfWeek.Friday => ($"Sắp được thư giãn rồi! Còn {h} tiếng nữa!", "grid_tuan", 2, 4, 4, null),
                DayOfWeek.Saturday => m > 1110
                    ? ($"Tối Thứ 7 rồi! Lên đồ đi chơi nốt {h} tiếng hôm nay!", "di_choi", 1, 1, 0, null)
                    : ($"Nốt {h} tiếng hôm nay nữa là quẩy thôi!", "grid_tuan", 2, 4, 5, null),
                _ => ($"Còn {h} tiếng nữa hết ngày!", "grid_tuan", 2, 4, 3, null)
            };
        }
        public static (string msg, string sheet, int rows, int cols, int idx, string? bg) GetWidgetState(DateTime now, int h) {
            var hol = GetHolidayInfo(now);
            if (hol != null) return (hol.Value.todayMsg, "grid_le", 2, 3, hol.Value.idx, hol.Value.bg);

            var tom = GetHolidayInfo(now.AddDays(1));
            if (tom != null) return ($"Mai là lễ {tom.Value.name} rồi! Còn {h} tiếng!", "grid_tuan", 2, 4, 4, null);

            int m = now.Hour * 60 + now.Minute;

            if (m >= 1350 || m < 360)
                return ("Khuya rồi, đi ngủ sớm giữ sức khỏe nha!", "grid_gio", 2, 3, 5, null);

            if (now.DayOfWeek == DayOfWeek.Sunday)
                return m >= 1080
                    ? ($"Mai là Thứ 2 rồi... Còn {h} tiếng nữa thôi!", "grid_gio", 2, 3, 4, null)
                    : ($"Thư giãn đi chơi thôi! Còn {h} tiếng hết Chủ Nhật", "di_choi", 1, 1, 0, null);

            if (m >= 360 && m < 480)
                return ($"Chào buổi sáng! Còn {h} tiếng nữa hết ngày", "grid_gio", 2, 3, 0, null);

            if (m >= 480 && m <= 510)
                return ("8h vô làm rồi! Tập trung chiến đấu thôi!", "di_lam", 1, 1, 0, null);

            if (m >= 690 && m < 720)
                return ("11h30 rồi, gần tới giờ trưa đói bụng quá...", "grid_trua", 2, 2, 0, null);

            if (m >= 720 && m < 750)
                return ("12h rồi! Đi ăn cơm thôi nạp năng lượng!", "grid_trua", 2, 2, 1, null);

            if (m >= 750 && m < 795)
                return ("12h30 chuẩn bị ngủ trưa chút lấy sức nào", "grid_trua", 2, 2, 2, null);

            if (m >= 795 && m <= 825)
                return ("13h15 rồi! Làm tiếp thôi chiều nay cố lên!", "grid_tuan", 2, 4, 2, null);

            if (m >= 1020 && m < 1050)
                return ("17h rồi! Sắp tới giờ tan làm/tan học rồi!", "grid_trua", 2, 2, 3, null);

            if (m >= 1050 && m <= 1110)
                return ("Tan làm rồi! Vươn vai xả hơi thôi nào!", "grid_gio", 2, 3, 1, null);

            return now.DayOfWeek switch {
                DayOfWeek.Monday => ($"Còn {h} tiếng nữa là hết Thứ 2 rồi!", "grid_tuan", 2, 4, 0, null),
                DayOfWeek.Tuesday => ($"Mai là giữa tuần rồi! Cố lên còn {h} tiếng!", "grid_tuan", 2, 4, 1, null),
                DayOfWeek.Wednesday => ($"Sắp hết một ngày rồi, còn {h} tiếng nữa...", "grid_tuan", 2, 4, 2, null),
                DayOfWeek.Thursday => ($"Còn {h} tiếng tới Thứ 6, mốt là Thứ 7!", "grid_tuan", 2, 4, 3, null),
                DayOfWeek.Friday => ($"Sắp được thư giãn rồi! Còn {h} tiếng nữa!", "grid_tuan", 2, 4, 4, null),
                DayOfWeek.Saturday => m > 1110
                    ? ($"Tối Thứ 7 rồi! Lên đồ đi chơi nốt {h} tiếng hôm nay!", "di_choi", 1, 1, 0, null)
                    : ($"Nốt {h} tiếng hôm nay nữa là quẩy thôi!", "grid_tuan", 2, 4, 5, null),
                _ => ($"Còn {h} tiếng nữa hết ngày!", "grid_tuan", 2, 4, 3, null)
            };
        }
        private static (string name, string todayMsg, int idx, string bg)? GetHolidayInfo(DateTime d) {
            if (d.Month == 1 && d.Day == 1) return ("Tết Dương Lịch", "Chúc mừng Năm Mới 1/1! Khởi đầu rực rỡ!", 5, "bg_tet_duong");
            if (d.Month == 4 && d.Day == 30) return ("30/4", "Mừng Ngày Giải phóng 30/4! Nghỉ lễ vui vẻ!", 2, "bg_30_4");
            if (d.Month == 5 && d.Day == 1) return ("Quốc tế Lao động 1/5", "Mừng Quốc tế Lao động 1/5! Xả hơi thôi!", 2, "bg_30_4");
            if (d.Month == 9 && d.Day == 2) return ("Quốc Khánh 2/9", "Mừng Quốc Khánh 2/9! Tự hào Việt Nam!", 3, "bg_2_9");
            if (d.Month == 11 && d.Day == 24) return ("Văn hóa Việt Nam 24/11", "Mừng Ngày Văn hóa Việt Nam 24/11!", 2, "bg_van_hoa");
            var (ld, lm, leap) = GetLunarParts(d);
            if (!leap) {
                if (lm == 1 && ld >= 1 && ld <= 3) return ("Tết Nguyên Đán", $"Chúc mừng Năm Mới (Mùng {ld} Tết)!", 0, "bg_tet");
                if (lm == 3 && ld == 10) return ("Giỗ Tổ Hùng Vương", "Giỗ Tổ Hùng Vương 10/3 Âm lịch!", 1, "bg_hung_vuong");
                if (lm == 8 && ld == 15) return ("Tết Trung Thu", "Vui Tết Trung Thu 15/8! Phá cỗ trông trăng!", 4, "bg_trung_thu");
            }
            return null;
        }

        public static Bitmap? CropAndCleanMood(Context context, string sheetName, int rows, int cols, int idx) {
            int resId = context.Resources?.GetIdentifier(sheetName, "drawable", context.PackageName) ?? 0;
            if (resId == 0) return null;
            Bitmap? sheet = BitmapFactory.DecodeResource(context.Resources, resId);
            if (sheet == null) return null;

            Bitmap outBmp;
            if (rows == 1 && cols == 1) {
                outBmp = sheet.Copy(Bitmap.Config.Argb8888!, true)!;
            } else {
                int r = idx / cols, c = idx % cols, cellW = sheet.Width / cols, cellH = sheet.Height / rows;
                int m = 10; int x = c * cellW + m, y = r * cellH + m;
                if (sheetName == "grid_tuan" && r == 1) x = c * cellW + (cellW / 2) + m;
                int cw = Math.Max(10, cellW - m * 2), ch = Math.Max(10, cellH - m * 2);
                if (x + cw > sheet.Width) x = Math.Max(0, sheet.Width - cw);
                if (y + ch > sheet.Height) y = Math.Max(0, sheet.Height - ch);
                outBmp = Bitmap.CreateBitmap(sheet, x, y, cw, ch).Copy(Bitmap.Config.Argb8888!, true)!;
            }

            int[] px = new int[outBmp.Width * outBmp.Height];
            outBmp.GetPixels(px, 0, outBmp.Width, 0, 0, outBmp.Width, outBmp.Height);
            for (int i = 0; i < px.Length; i++) {
                int p = px[i];
                if (((p >> 16) & 0xFF) > 235 && ((p >> 8) & 0xFF) > 235 && (p & 0xFF) > 235) px[i] = 0;
            }
            outBmp.SetPixels(px, 0, outBmp.Width, 0, 0, outBmp.Width, outBmp.Height);
            return Bitmap.CreateScaledBitmap(outBmp, 340, 340, true);
        }

        private static Bitmap DrawCleanBg(Context ctx, Color col, int radDp, string? bgName, ref bool isDark) {
            int w = 360, h = 170; Bitmap bmp = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888!);
            Canvas c = new Canvas(bmp); Paint p = new Paint(PaintFlags.AntiAlias); float r = radDp * 1.15f; RectF rect = new RectF(0, 0, w, h);
            int bgId = !string.IsNullOrEmpty(bgName) ? (ctx.Resources?.GetIdentifier(bgName, "drawable", ctx.PackageName) ?? 0) : 0;
            if (bgId != 0) {
                Bitmap? src = BitmapFactory.DecodeResource(ctx.Resources, bgId);
                if (src != null) { isDark = false; p.SetShader(new BitmapShader(Bitmap.CreateScaledBitmap(src, w, h, true), Shader.TileMode.Clamp!, Shader.TileMode.Clamp!)); c.DrawRoundRect(rect, r, r, p); return bmp; }
            }
            p.Color = col; c.DrawRoundRect(rect, r, r, p); return bmp;
        }

        public static Typeface GetFontTypeface(string key) => key switch {
            "serif" => Typeface.Create(Typeface.Serif, TypefaceStyle.Bold)!,
            "mono" => Typeface.Create(Typeface.Monospace, TypefaceStyle.Bold)!,
            "italic" => Typeface.Create(Typeface.SansSerif, TypefaceStyle.BoldItalic)!,
            "light" => Typeface.Create("sans-serif-light", TypefaceStyle.Normal)!,
            "casual" => Typeface.Create("casual", TypefaceStyle.Bold)!,
            _ => Typeface.Create(Typeface.SansSerif, TypefaceStyle.Bold)!
        };

        public static string GetVietnameseDayName(DayOfWeek d) => d switch {
            DayOfWeek.Monday => "Thứ Hai",
            DayOfWeek.Tuesday => "Thứ Ba",
            DayOfWeek.Wednesday => "Thứ Tư",
            DayOfWeek.Thursday => "Thứ Năm",
            DayOfWeek.Friday => "Thứ Sáu",
            DayOfWeek.Saturday => "Thứ Bảy",
            DayOfWeek.Sunday => "Chủ Nhật",
            _ => ""
        };

        public static (int day, int month, bool isLeap) GetLunarParts(DateTime d) {
            var l = new ChineseLunisolarCalendar();
            int y = l.GetYear(d), m = l.GetMonth(d), day = l.GetDayOfMonth(d), lm = l.GetLeapMonth(y);
            bool leap = false;
            if (lm > 0) { if (m == lm) { leap = true; m--; } else if (m > lm) m--; }
            return (day, m, leap);
        }

        public static string GetLunarShort(DateTime d) {
            var (day, m, leap) = GetLunarParts(d);
            return $"{day}/{m}{(leap ? "N" : "")}";
        }
    }
}
