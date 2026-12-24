using BetterAstralParty;

// Production pure layout functions; dimensions are simulated FairyGUI logical root units.
// No claim about physical DPI, font measurement, native raycasts or runtime resize events.
static class ResolutionCheck
{
    internal static void Run()
    {
        foreach (var (w,h) in new[] { (1280f,720f),(1600f,900f),(1920f,1080f),(2560f,1440f),(3840f,2160f) })
        {
            var checks=0;
            void Check(bool ok, string name) { checks++; if(!ok) throw new Exception($"Resolution {w}x{h}: {name}"); }
            void Inside(float x,float y,float width,float height,float margin,string name) =>
                Check(float.IsFinite(x+y+width+height) && width>0 && height>0 && x>=margin-.02f && y>=margin-.02f
                    && x+width<=w-margin+.02f && y+height<=h-margin+.02f,name);
            var menuScale=MenuLayout.FitScale(w,h);
            foreach(var entrance in new[] { 0f,.5f,1f })
                Inside((w-MenuLayout.Width*menuScale)/2,(h-MenuLayout.Height*menuScale)/2+(1-entrance)*24,
                    MenuLayout.Width*menuScale,MenuLayout.Height*menuScale,0,"settings entrance bounds");
            foreach(var rows in new[] { 0,7,20,50 })
            foreach(var fraction in new[] { 0f,.5f,1f })
            {
                var content=MenuLayout.ContentHeight(rows==0 ? 0 : MenuLayout.ToggleY(rows-1)+MenuLayout.ToggleHeight-MenuLayout.SettingsY);
                var marker=MenuLayout.ScrollMarker(MenuLayout.SettingsHeight,content,(content-MenuLayout.SettingsHeight)*fraction);
                Check(marker.Y>=0 && marker.Height>=24 && marker.Y+marker.Height<=MenuLayout.SettingsHeight+.01f,"scroll bounds");
            }
            var categorized = new HashSet<string>(StringComparer.Ordinal);
            foreach (var general in new[] { false, true })
            {
                var bottom = 0f;
                for (var index = 0; index < MenuLayout.Sections.Length; index++)
                {
                    var section = MenuLayout.Sections[index];
                    if (section.General != general) continue;
                    Check(section.Actions.Length > 0 && MenuLayout.SectionY(index) >= bottom, "settings categories do not overlap previous controls");
                    bottom = MenuLayout.SectionY(index) + MenuLayout.SectionHeight;
                    foreach (var action in section.Actions)
                    {
                        Check(categorized.Add(action), "settings control has exactly one category");
                        Check(MenuLayout.SettingY(action) >= bottom, "category heading and settings rows do not overlap");
                        bottom = MenuLayout.SettingY(action) + MenuLayout.RowHeight(action) - 5;
                    }
                }
                var content = MenuLayout.ContentHeight(bottom);
                Check(bottom - (content - MenuLayout.SettingsHeight) <= MenuLayout.SettingsHeight, "last categorized setting is reachable above the fixed footer");
            }
            foreach (var slider in MenuLayout.Sliders)
                Check(MenuLayout.SettingY(slider + "Value") == MenuLayout.SettingY(slider), "slider value label shares its categorized row: " + slider);
            foreach(var desired in new[] { .75f,1f,1.5f })
            {
                // The KO view over the fighters' headers, together and parted: the panel scales with the height, the headers with it.
                var scale=h/1080f; var k=Math.Min(desired,1)*scale; var word=CardDiceLayout.Word(w,300*scale,scale);
                if (w>=h*1.33f) foreach(var parted in new[] { -1f,9f }) for (var side=0;side<2;side++) for (var face=1;face<=6;face++)
                {
                    var die=CardDiceLayout.Place(side,face,200,9,parted,0); var half=CardDiceLayout.Face/2*die.Scale*k;
                    Inside(word.X+die.X*k-half,word.Y+die.Y*k-half,2*half,2*half,0,"KO view's faces");
                }
                foreach(var cw in new[] { 440f,460f })
                foreach(var ch in new[] { 620f,644f,900f,1400f })
                foreach(var x in new[] { 0f,w/2,w })
                foreach(var y in new[] { 0f,h/2,h })
                {
                    var popup=PingDetailsLayout.Place(w,h,x,y,desired,cw,ch);
                    Inside(popup.X,popup.Y,cw*popup.Scale,ch*popup.Scale,16,"card/chip popup bounds");
                }
                foreach(var attacker in new[] { false,true })
                foreach(var count in new[] { 0,1,3,4,8,13,14,26 })
                foreach(var x in new[] { 16f,w*.3f,w*.7f,w-16 })
                foreach(var y in new[] { 0f,h*.7f,h-20 })
                {
                    var (_,_,width,height,small)=BattleStatusLayout.Grid(count,true);
                    var buff=BattleStatusLayout.BelowHp(x,y,width,height,desired*small,w,h,attacker);
                    Check(buff!=null,"buff positive available space");
                    var b=buff!.Value;
                    Inside(b.X,b.Y,width*b.Scale,height*b.Scale,8,"buff row bounds");
                    Check(Math.Abs((attacker ? b.X+width*b.Scale : b.X)-x)<.02f,"HP anchor alignment");
                }
            }
            // Every cell of the open row, not just the first/last. Test the enlarged footprint and its hit corners.
            var unit=w/1920f;
            var minTextGap=float.MaxValue;
            for(int columns=1;columns<=7;columns++)
            for(int rows=1;rows<=11;rows++)
            for(int row=0;row<rows;row++)
            {
                var cell=HandLayout.ClickRow(w,h,rows,row,1.5f,HandLayout.Place(w,h,columns,0,rows,0).Y);
                var focus=HandLayout.Focus(cell);
                Inside(focus.X,focus.Y,focus.Width,focus.Height,0,"expanded card bounds");
                var gap=h-37*unit-(focus.Y+focus.Height+3*unit);
                minTextGap=Math.Min(minTextGap,gap);
                Check(gap>0,"focus outline vs category label");
                foreach(var x in new[] { focus.X-3*unit,focus.X+focus.Width+3*unit })
                foreach(var y in new[] { focus.Y-3*unit,focus.Y+focus.Height+3*unit })
                    Check(HandLayout.InFocus(x,y,cell,3*unit),"focus corner hit");
            }
            Console.WriteLine($"RESOLUTION PASS {w}x{h}: {checks} assertions; minimum hand-outline/category gap={minTextGap:F2} logical units.");
        }
        Console.WriteLine("Resolution coverage: geometry only. Native anchors/fonts/text clipping/raycast/animation/physical DPI require runtime; no whole-UI certification.");
    }
}
