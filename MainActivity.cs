using Android.App; using Android.Content; using Android.Graphics; using Android.Graphics.Drawables; using Android.OS; using Android.Views; using Android.Widget; using System; using System.Globalization;
namespace LichHay {
    [Activity(Icon = "@drawable/app_logo", Label = "Lịch Hay", MainLauncher = true, Exported = true, Theme = "@android:style/Theme.Material.Light.NoActionBar")]
    public class MainActivity : Activity {
        private DateTime _cur = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1), _selDate = DateTime.Now.Date;
        private string _color = "#D9A74A", _txtColor = "AUTO", _fontKey = "sans"; private int _alpha = 95, _radius = 24, _tab = 0;
        private LinearLayout? _tabCal, _tabCd, _tabWid, _tabTool, _heroCard, _monthBox, _gridBox, _cardPreview;
        private TextView? _txtTopTitle, _txtHMonth, _txtHDow, _txtHSolar, _txtHLunar, _txtHCanChi, _txtMTitle, _txtStripMsg, _txtAppCd, _txtToday;
        private ImageView? _imgAppMood;
        protected override void OnCreate(Bundle? savedInstanceState) {
            base.OnCreate(savedInstanceState);
            var p = GetSharedPreferences("WidgetPrefs", FileCreationMode.Private);
            _color = p?.GetString("BgColor", "#D9A74A") ?? "#D9A74A"; _alpha = p?.GetInt("BgAlpha", 95) ?? 95;
            _radius = p?.GetInt("BgRadius", 24) ?? 24; _txtColor = p?.GetString("TextColor", "AUTO") ?? "AUTO"; _fontKey = p?.GetString("FontKey", "sans") ?? "sans";

            var mainWrap = new LinearLayout(this) { Orientation = Orientation.Vertical };
            mainWrap.SetBackgroundColor(Color.ParseColor("#FAF5E8")); mainWrap.SetFitsSystemWindows(true);

            var topBar = new LinearLayout(this) { Orientation = Orientation.Horizontal }; topBar.SetGravity(GravityFlags.CenterVertical); topBar.SetPadding(32, 36, 24, 16);
            _txtTopTitle = new TextView(this) { Text = "LỊCH VẠN NIÊN 2026", TextSize = 17f, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) };
            _txtTopTitle.SetTypeface(null, TypefaceStyle.Bold); _txtTopTitle.SetTextColor(Color.ParseColor("#2E261B"));
            var bPrev = MakeBtn("‹", "#EFE6D5", "#2E261B", 95); var bNext = MakeBtn("›", "#EFE6D5", "#2E261B", 95);
            topBar.AddView(_txtTopTitle); topBar.AddView(bPrev); topBar.AddView(bNext); mainWrap.AddView(topBar);

            var scroll = new ScrollView(this) { FillViewport = true, LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f) };
            var content = new LinearLayout(this) { Orientation = Orientation.Vertical }; content.SetPadding(28, 8, 28, 28);
            scroll.AddView(content); mainWrap.AddView(scroll);

            _tabCal = new LinearLayout(this) { Orientation = Orientation.Vertical };
            _heroCard = new LinearLayout(this) { Orientation = Orientation.Vertical }; _heroCard.SetGravity(GravityFlags.Center); _heroCard.SetPadding(28, 32, 28, 32);
            _txtHMonth = MakeTv(14f, "#FFFFFF", true); _txtHDow = MakeTv(13f, "#FEF3C7", true); _txtHDow.SetPadding(0, 12, 0, 0);
            _txtHSolar = MakeTv(56f, "#FFFFFF", true); _txtHLunar = MakeTv(14.5f, "#FFFFFF", true);
            _txtHCanChi = MakeTv(11.5f, "#FEF9C3", false); _txtHCanChi.SetPadding(0, 8, 0, 4);
            var tvHd = MakeTv(11f, "#FEF9C3", false); tvHd.Text = "Giờ Hoàng Đạo: Tý, Sửu, Mão, Ngọ, Thân, Dậu";
            var tvBadge = MakeTv(11f, "#78350F", true); tvBadge.Text = "🔥 Ngày Hoàng Đạo (Tốt)"; tvBadge.SetPadding(24, 6, 24, 6);
            var bgBadge = new GradientDrawable(); bgBadge.SetColor(Color.ParseColor("#FDE68A")); bgBadge.SetCornerRadius(30f); tvBadge.Background = bgBadge;
            _heroCard.AddView(_txtHMonth); _heroCard.AddView(_txtHDow); _heroCard.AddView(_txtHSolar); _heroCard.AddView(_txtHLunar); _heroCard.AddView(_txtHCanChi); _heroCard.AddView(tvHd); _heroCard.AddView(tvBadge);
            _tabCal.AddView(_heroCard);
            _monthBox = MakeCard();
            _txtMTitle = MakeTv(14f, "#2E261B", true); _txtMTitle.Gravity = GravityFlags.Center; _txtMTitle.SetPadding(0, 0, 0, 14);
            _monthBox.AddView(_txtMTitle);
            var dowRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            string[] dows = { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };
            for (int i = 0; i < 7; i++) { var tv = MakeTv(11.5f, i == 6 ? "#DC2626" : "#78716C", true); tv.Text = dows[i]; tv.Gravity = GravityFlags.Center; tv.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f); dowRow.AddView(tv); }
            _gridBox = new LinearLayout(this) { Orientation = Orientation.Vertical }; _gridBox.SetPadding(0, 8, 0, 0);
            _monthBox.AddView(dowRow); _monthBox.AddView(_gridBox); _tabCal.AddView(_monthBox);

            var stripCard = MakeCard(); stripCard.Orientation = Orientation.Horizontal; stripCard.SetGravity(GravityFlags.CenterVertical);
            var imgStrip = new ImageView(this) { LayoutParameters = new LinearLayout.LayoutParams(0, 110, 1.45f) }; imgStrip.SetImageBitmap(BuildWeekStrip());
            _txtStripMsg = MakeTv(11.5f, "#2E261B", true); _txtStripMsg.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f); _txtStripMsg.SetPadding(14, 0, 0, 0);
            stripCard.AddView(imgStrip); stripCard.AddView(_txtStripMsg); _tabCal.AddView(stripCard);

            var goodCard = MakeCard();
            goodCard.AddView(MakeTv(13f, "#2E261B", true, "Xem Ngày Tốt Xấu"));
            var tvTk = MakeTv(11f, "#78716C", false, "Tiết khí: Đại Tuyết  |  Trực: Định  |  Hướng xuất hành: Tây Nam"); tvTk.SetPadding(0, 6, 0, 8);
            goodCard.AddView(tvTk); goodCard.AddView(MakeTv(11.5f, "#44403C", true, "Hôm nay là ngày tốt để khởi đầu công việc mới."));
            _tabCal.AddView(goodCard); content.AddView(_tabCal);

            _tabCd = new LinearLayout(this) { Orientation = Orientation.Vertical, Visibility = ViewStates.Gone };
            _cardPreview = new LinearLayout(this) { Orientation = Orientation.Horizontal }; _cardPreview.SetGravity(GravityFlags.CenterVertical); _cardPreview.SetPadding(24, 24, 24, 24);
            _imgAppMood = new ImageView(this) { LayoutParameters = new LinearLayout.LayoutParams(180, 180) };
            var pTxt = new LinearLayout(this) { Orientation = Orientation.Vertical, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) }; pTxt.SetPadding(20, 0, 0, 0);
            _txtAppCd = MakeTv(14.5f, "#0F172A", true); _txtToday = MakeTv(12f, "#334155", true); _txtToday.SetPadding(0, 8, 0, 0);
            pTxt.AddView(_txtAppCd); pTxt.AddView(_txtToday); _cardPreview.AddView(_imgAppMood); _cardPreview.AddView(pTxt); _tabCd.AddView(_cardPreview);

            var testCard = MakeCard(); testCard.AddView(MakeTv(12.5f, "#2E261B", true, "Mô phỏng khung giờ & Ngày lễ trên Widget:"));
            var tRow = new LinearLayout(this) { Orientation = Orientation.Horizontal }; tRow.SetPadding(0, 12, 0, 0);
            string[] tS = { "2026-12-14 07:00:00", "2026-12-14 09:30:00", "2026-12-15 11:45:00", "2026-12-16 12:15:00", "2026-12-17 12:45:00", "2026-12-18 17:15:00", "2026-12-18 17:45:00", "2026-12-19 20:00:00", "2026-12-20 10:00:00", "2026-12-20 19:00:00" };
            string[] hS = { "2026-12-31 15:00:00", "2026-01-01 10:00:00", "2026-02-17 10:00:00", "2026-04-26 10:00:00", "2026-04-30 10:00:00", "2026-09-02 10:00:00", "2026-09-25 10:00:00", "2026-11-24 10:00:00" };
            int iT = 0, iH = 0;
            var bTT = MakeBtn("Test Giờ", "#FAF5E8", "#B45309", 0, 1f); bTT.Click += (s, e) => { string t = tS[iT++ % tS.Length]; GetSharedPreferences("WidgetPrefs", FileCreationMode.Private)?.Edit()?.PutString("SimTime", t)?.Apply(); RefreshAll(); Toast.MakeText(this, t, ToastLength.Short)?.Show(); };
            var bTH = MakeBtn("Test Lễ", "#FAF5E8", "#B45309", 0, 1f); bTH.Click += (s, e) => { string t = hS[iH++ % hS.Length]; GetSharedPreferences("WidgetPrefs", FileCreationMode.Private)?.Edit()?.PutString("SimTime", t)?.Apply(); RefreshAll(); Toast.MakeText(this, t, ToastLength.Short)?.Show(); };
            var bTR = MakeBtn("Giờ Thật", "#EFE6D5", "#2E261B", 0, 1f); bTR.Click += (s, e) => { GetSharedPreferences("WidgetPrefs", FileCreationMode.Private)?.Edit()?.Remove("SimTime")?.Apply(); RefreshAll(); Toast.MakeText(this, "Đã về giờ thật!", ToastLength.Short)?.Show(); };
            tRow.AddView(bTT); tRow.AddView(bTH); tRow.AddView(bTR); testCard.AddView(tRow); _tabCd.AddView(testCard); content.AddView(_tabCd);
            _tabWid = new LinearLayout(this) { Orientation = Orientation.Vertical, Visibility = ViewStates.Gone };
            var wCard = MakeCard();
            wCard.AddView(MakeTv(13f, "#2E261B", true, "Tùy chỉnh Màu nền, Trong suốt & Bo góc Widget:"));
            string[] cols1 = { "#D9A74A", "#DCEAFB", "#F7C6D0", "#BCE8CE", "#DDD0F5", "#FFFFFF" };
            string[] cols2 = { "#A5F3FC", "#FED7AA", "#FBCFE8", "#D9F99D", "#C7D2FE", "#1E293B" };
            foreach (var rc in new[] { cols1, cols2 }) {
                var r = new LinearLayout(this) { Orientation = Orientation.Horizontal }; r.SetPadding(0, 6, 0, 6);
                foreach (string c in rc) { string hex = c; var b = MakeBtn("", hex, "#000000", 0, 1f); b.Click += (s, e) => { _color = hex; SaveAndRefresh(); }; r.AddView(b); }
                wCard.AddView(r);
            }
            var imgPal = new ImageView(this) { LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 100) };
            int pw = 360, ph = 60; Bitmap palBmp = Bitmap.CreateBitmap(pw, ph, Bitmap.Config.Argb8888!); int[] px = new int[pw * ph];
            for (int y = 0; y < ph; y++) { float sat = y < ph / 2 ? (0.15f + 0.85f * y / (ph / 2f)) : 1.0f; float val = y < ph / 2 ? 1.0f : (1.0f - 0.65f * (y - ph / 2f) / (ph / 2f)); for (int x = 0; x < pw; x++) px[y * pw + x] = Color.HSVToColor(new float[] { x, sat, val }); }
            palBmp.SetPixels(px, 0, pw, 0, 0, pw, ph); imgPal.SetImageBitmap(palBmp);
            imgPal.Touch += (s, e) => { if (e.Event != null && imgPal.Width > 0 && imgPal.Height > 0) { int tx = Math.Clamp((int)(e.Event.GetX() * pw / imgPal.Width), 0, pw - 1); int ty = Math.Clamp((int)(e.Event.GetY() * ph / imgPal.Height), 0, ph - 1); _color = $"#{palBmp.GetPixel(tx, ty) & 0xFFFFFF:X6}"; UpdateStyle(); if (e.Event.Action == MotionEventActions.Up) SaveAndRefresh(); } e.Handled = true; };
            wCard.AddView(imgPal);

            var sAlpha = new SeekBar(this) { Max = 100, Progress = _alpha }; var sRad = new SeekBar(this) { Max = 40, Progress = _radius };
            sAlpha.ProgressChanged += (s, e) => { if (e.FromUser) { _alpha = Math.Max(15, e.Progress); UpdateStyle(); } }; sAlpha.StopTrackingTouch += (s, e) => SaveAndRefresh();
            sRad.ProgressChanged += (s, e) => { if (e.FromUser) { _radius = e.Progress; UpdateStyle(); } }; sRad.StopTrackingTouch += (s, e) => SaveAndRefresh();
            wCard.AddView(MakeTv(11.5f, "#44403C", true, "Độ trong suốt:")); wCard.AddView(sAlpha);
            wCard.AddView(MakeTv(11.5f, "#44403C", true, "Độ bo góc:")); wCard.AddView(sRad);

            wCard.AddView(MakeTv(12f, "#2E261B", true, "Màu chữ & 6 Kiểu chữ:"));
            var tcRow = new LinearLayout(this) { Orientation = Orientation.Horizontal }; tcRow.SetPadding(0, 6, 0, 6);
            string[] tcVals = { "AUTO", "#0F172A", "#FFFFFF", "#1D4ED8", "#DC2626", "#451A03" };
            for (int i = 0; i < 6; i++) { string v = tcVals[i]; var b = MakeBtn(i == 0 ? "Auto" : "", i == 0 ? "#EFE6D5" : v, "#0F172A", 0, 1f); b.Click += (s, e) => { _txtColor = v; SaveAndRefresh(); }; tcRow.AddView(b); }
            wCard.AddView(tcRow);

            string[] fNames = { "Hiện đại", "Cổ điển", "Kỹ thuật", "Nghiêng", "Mảnh", "Nét mềm" }; string[] fKeys = { "sans", "serif", "mono", "italic", "light", "casual" };
            for (int r = 0; r < 2; r++) {
                var fr = new LinearLayout(this) { Orientation = Orientation.Horizontal }; fr.SetPadding(0, 4, 0, 4);
                for (int c = 0; c < 3; c++) { int idx = r * 3 + c; string fk = fKeys[idx]; var b = MakeBtn(fNames[idx], "#FAF5E8", "#2E261B", 0, 1f); b.Click += (s, e) => { _fontKey = fk; SaveAndRefresh(); }; fr.AddView(b); }
                wCard.AddView(fr);
            }
            _tabWid.AddView(wCard); content.AddView(_tabWid);

            _tabTool = new LinearLayout(this) { Orientation = Orientation.Vertical, Visibility = ViewStates.Gone };
            var utilCard = MakeCard();
            utilCard.AddView(MakeTv(13f, "#2E261B", true, "Hệ thống & Bản quyền:"));
            var bReset = MakeBtn("↺ Khôi phục mặc định (Cả App & Widget)", "#FEE2E2", "#991B1B", ViewGroup.LayoutParams.MatchParent);
            bReset.Click += (s, e) => { _color = "#D9A74A"; _alpha = 95; _radius = 24; _txtColor = "AUTO"; _fontKey = "sans"; _selDate = DateTime.Now.Date; _cur = new DateTime(_selDate.Year, _selDate.Month, 1); sAlpha.Progress = _alpha; sRad.Progress = _radius; GetSharedPreferences("WidgetPrefs", FileCreationMode.Private)?.Edit()?.Clear()?.Apply(); SaveAndRefresh(); Toast.MakeText(this, "Đã khôi phục mặc định toàn bộ!", ToastLength.Short)?.Show(); };
            utilCard.AddView(bReset);
            var tvAuthor = MakeTv(12f, "#78716C", true, "© 2026 Lịch Hay • Tác giả: TomK\nPhiên bản tối ưu cho HyperOS"); tvAuthor.Gravity = GravityFlags.Center; tvAuthor.SetPadding(0, 24, 0, 8);
            utilCard.AddView(tvAuthor); _tabTool.AddView(utilCard); content.AddView(_tabTool);

            var navBar = new LinearLayout(this) { Orientation = Orientation.Horizontal }; navBar.SetBackgroundColor(Color.White); navBar.SetPadding(6, 8, 6, 16);
            string[] navNames = { "📅 Lịch Ngày", "🗓 Lịch Tháng", "⏱ Đếm Ngược", "🎨 Widget", "⚙ Tiện Ích" };
            Button[] navBtns = new Button[5];
            for (int i = 0; i < 5; i++) {
                int idx = i; navBtns[i] = MakeBtn(navNames[i], i == 0 ? "#FAF5E8" : "#FFFFFF", i == 0 ? "#B45309" : "#78716C", 0, 1f);
                navBtns[i].TextSize = 9.5f;
                navBtns[i].Click += (s, e) => {
                    _tab = idx;
                    for (int k = 0; k < 5; k++) { ((GradientDrawable)navBtns[k].Background!).SetColor(Color.ParseColor(k == idx ? "#FAF5E8" : "#FFFFFF")); navBtns[k].SetTextColor(Color.ParseColor(k == idx ? "#B45309" : "#78716C")); }
                    _tabCal!.Visibility = idx <= 1 ? ViewStates.Visible : ViewStates.Gone;
                    _heroCard!.Visibility = idx == 0 ? ViewStates.Visible : ViewStates.Gone;
                    _tabCd!.Visibility = idx == 2 ? ViewStates.Visible : ViewStates.Gone;
                    _tabWid!.Visibility = idx == 3 ? ViewStates.Visible : ViewStates.Gone;
                    _tabTool!.Visibility = idx == 4 ? ViewStates.Visible : ViewStates.Gone;
                };
                navBar.AddView(navBtns[i]);
            }
            mainWrap.AddView(navBar); SetContentView(mainWrap);

            bPrev.Click += (s, e) => { _cur = _cur.AddMonths(-1); Render(); }; bNext.Click += (s, e) => { _cur = _cur.AddMonths(1); Render(); };
            _txtMTitle!.Click += (s, e) => {
                var box = new LinearLayout(this) { Orientation = Orientation.Horizontal }; box.SetGravity(GravityFlags.Center);
                var npM = new NumberPicker(this) { MinValue = 1, MaxValue = 12, Value = _cur.Month }; var npY = new NumberPicker(this) { MinValue = 1900, MaxValue = 2100, Value = _cur.Year };
                box.AddView(npM); box.AddView(npY);
                new AlertDialog.Builder(this)!.SetTitle("Chọn Tháng / Năm")!.SetView(box)!.SetPositiveButton("Xem", (ds, de) => { _selDate = new DateTime(npY.Value, npM.Value, Math.Min(_selDate.Day, DateTime.DaysInMonth(npY.Value, npM.Value))); _cur = new DateTime(npY.Value, npM.Value, 1); RefreshAll(); })!.Show();
            };
            RefreshAll();
        }
        private LinearLayout MakeCard() { var c = new LinearLayout(this) { Orientation = Orientation.Vertical }; c.SetPadding(24, 22, 24, 22); var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent); lp.SetMargins(0, 18, 0, 0); c.LayoutParameters = lp; var gd = new GradientDrawable(); gd.SetColor(Color.White); gd.SetCornerRadius(38f); gd.SetStroke(2, Color.ParseColor("#EFE6D5")); c.Background = gd; return c; }
        private TextView MakeTv(float sz, string col, bool bold, string txt = "") { var tv = new TextView(this) { Text = txt, TextSize = sz }; tv.SetTextColor(Color.ParseColor(col)); if (bold) tv.SetTypeface(null, TypefaceStyle.Bold); return tv; }
        private Button MakeBtn(string txt, string bg, string fg, int w, float weight = 0f) { var b = new Button(this) { Text = txt, TextSize = 10.5f }; b.SetPadding(2, 2, 2, 2); b.SetTextColor(Color.ParseColor(fg)); var gd = new GradientDrawable(); gd.SetColor(Color.ParseColor(bg)); gd.SetCornerRadius(20f); b.Background = gd; var lp = weight > 0 ? new LinearLayout.LayoutParams(0, 84, weight) : new LinearLayout.LayoutParams(w, 84); lp.SetMargins(3, 2, 3, 2); b.LayoutParameters = lp; return b; }
        private void SaveAndRefresh() { var ed = GetSharedPreferences("WidgetPrefs", FileCreationMode.Private)?.Edit(); ed?.PutString("BgColor", _color); ed?.PutInt("BgAlpha", _alpha); ed?.PutInt("BgRadius", _radius); ed?.PutString("TextColor", _txtColor); ed?.PutString("FontKey", _fontKey); ed?.Apply(); RefreshAll(); }
        private void RefreshAll() {
            string? sim = GetSharedPreferences("WidgetPrefs", FileCreationMode.Private)?.GetString("SimTime", "");
            DateTime now = !string.IsNullOrEmpty(sim) && DateTime.TryParse(sim, out DateTime ps) ? ps : DateTime.Now;
            var st = FridayWidgetProvider.GetWidgetState(now, Math.Max(1, (int)Math.Ceiling((now.Date.AddDays(1) - now).TotalHours)));
            var (ld, lm, _) = FridayWidgetProvider.GetLunarParts(_selDate);
            _txtHMonth!.Text = $"Tháng {_selDate.Month} / {_selDate.Year}"; _txtHDow!.Text = FridayWidgetProvider.GetVietnameseDayName(_selDate.DayOfWeek).ToUpper();
            _txtHSolar!.Text = _selDate.Day.ToString(); _txtHLunar!.Text = $"Ngày {ld} tháng {lm} Âm lịch"; _txtHCanChi!.Text = GetCanChi(_selDate);
            int toSun = ((int)DayOfWeek.Sunday - (int)now.DayOfWeek + 7) % 7;
            _txtStripMsg!.Text = toSun == 0 ? "Hôm nay là Chủ Nhật! Thư giãn thôi!" : $"Còn {toSun} ngày nữa là Chủ Nhật! Cố lên!";
            _txtAppCd!.Text = st.msg; _txtToday!.Text = $"{FridayWidgetProvider.GetVietnameseDayName(now.DayOfWeek)}, {now:dd/MM/yyyy} • Âm: {FridayWidgetProvider.GetLunarShort(now)}";
            var bmp = FridayWidgetProvider.CropAndCleanMood(this, st.sheet, st.rows, st.cols, st.idx); if (bmp != null) _imgAppMood!.SetImageBitmap(bmp);
            UpdateStyle(); Render(); FridayWidgetProvider.UpdateAllWidgets(this);
        }
        private void UpdateStyle() {
            Color rc; try { rc = Color.ParseColor(_color); } catch { rc = Color.ParseColor("#D9A74A"); }
            Color c = Color.Argb((int)(Math.Clamp(_alpha, 15, 100) * 255 / 100.0), rc.R, rc.G, rc.B);
            var gd1 = new GradientDrawable(); gd1.SetColor(c); gd1.SetCornerRadius(_radius * 2.2f); _heroCard!.Background = gd1;
            var gd2 = new GradientDrawable(); gd2.SetColor(c); gd2.SetCornerRadius(_radius * 2.2f); _cardPreview!.Background = gd2;
            bool isDark = ((0.299 * rc.R + 0.587 * rc.G + 0.114 * rc.B) / 255.0) < 0.55 && _alpha > 45;
            Color mt = _txtColor == "AUTO" ? (isDark ? Color.White : Color.ParseColor("#2E261B")) : Color.ParseColor(_txtColor);
            _txtAppCd!.SetTextColor(mt); _txtToday!.SetTextColor(_txtColor == "AUTO" ? (isDark ? Color.ParseColor("#FEF3C7") : Color.ParseColor("#57534E")) : mt);
            var tf = FridayWidgetProvider.GetFontTypeface(_fontKey); _txtAppCd.SetTypeface(tf, TypefaceStyle.Normal); _txtToday.SetTypeface(tf, TypefaceStyle.Normal);
        }
        private void Render() {
            _txtMTitle!.Text = $"THÁNG {_cur.Month} - {_cur.Year} ▾"; _gridBox!.RemoveAllViews();
            int off = ((int)_cur.DayOfWeek + 6) % 7; DateTime start = _cur.AddDays(-off);
            for (int r = 0; r < 5; r++) {
                var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
                for (int c = 0; c < 7; c++) {
                    DateTime d = start.AddDays(r * 7 + c); bool inM = d.Month == _cur.Month; bool isToday = d.Date == DateTime.Now.Date; bool isSel = d.Date == _selDate.Date;
                    var cell = new LinearLayout(this) { Orientation = Orientation.Vertical, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) }; cell.SetGravity(GravityFlags.Center); cell.SetPadding(2, 8, 2, 8);
                    if (isToday) { var pill = new GradientDrawable(); pill.SetColor(Color.ParseColor("#D97706")); pill.SetCornerRadius(40f); cell.Background = pill; }
                    else if (isSel) { var pill = new GradientDrawable(); pill.SetColor(Color.ParseColor("#FEF3C7")); pill.SetStroke(3, Color.ParseColor("#D97706")); pill.SetCornerRadius(40f); cell.Background = pill; }
                    var t1 = MakeTv(13.5f, isToday ? "#FFFFFF" : (!inM ? "#D6D3D1" : (d.DayOfWeek == DayOfWeek.Sunday ? "#DC2626" : "#2E261B")), true, d.Day.ToString()); t1.Gravity = GravityFlags.Center;
                    var t2 = MakeTv(9f, isToday ? "#FEF3C7" : (!inM ? "#E7E5E4" : "#78716C"), false, FridayWidgetProvider.GetLunarShort(d)); t2.Gravity = GravityFlags.Center;
                    cell.AddView(t1); cell.AddView(t2); cell.Click += (cs, ce) => { _selDate = d.Date; _cur = new DateTime(d.Year, d.Month, 1); RefreshAll(); };
                    row.AddView(cell);
                }
                _gridBox.AddView(row);
            }
        }
        private Bitmap BuildWeekStrip() { int w = 480, h = 90; Bitmap s = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888!); Canvas c = new Canvas(s); int cw = w / 6; for (int i = 0; i < 6; i++) { var m = FridayWidgetProvider.CropAndCleanMood(this, "grid_tuan", 2, 4, i); if (m != null) c.DrawBitmap(Bitmap.CreateScaledBitmap(m, cw - 6, h - 6, true), i * cw + 3, 3, null); } return s; }
        private static string GetCanChi(DateTime d) { string[] can = { "Canh", "Tân", "Nhâm", "Quý", "Giáp", "Ất", "Bính", "Đinh", "Mậu", "Kỷ" }; string[] chi = { "Thân", "Dậu", "Tuất", "Hợi", "Tý", "Sửu", "Dần", "Mão", "Thìn", "Tỵ", "Ngọ", "Mùi" }; int jdn = (int)(d.Date - new DateTime(1970, 1, 1)).TotalDays + 2440588; return $"Năm {can[d.Year % 10]} {chi[d.Year % 12]} - Ngày {can[(jdn + 9) % 10]} {chi[(jdn + 1) % 12]}"; }
    }
}
