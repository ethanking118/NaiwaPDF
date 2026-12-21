using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;

namespace BabelDOC {
    sealed class Companion : Control {
        readonly Timer tick = new Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Random random = new Random();
        readonly Bitmap[] sheets = new Bitmap[4];
        readonly string[] names = { "idle", "dance", "walk", "laugh" };
        readonly int[] count = {84,108,32,180};
        readonly int[] duration = {5600,2160,640,3960};
        int mode, frame;
        double location, target;
        public Companion() {
            DoubleBuffered = true;
            Dock = DockStyle.Fill;
            Margin = Padding.Empty;
            tick.Tick += delegate {
                long ms = clock.ElapsedMilliseconds;
                if(mode != 2 && ms >= duration[mode]) {
                    Play(mode == 0 && random.Next(3)==0 ? 1 : 0);
                    return;
                }
                int next = (int)((ms % duration[mode])*count[mode]/duration[mode]);
                double old = location;
                location += (target-location)*.11;
                if(next!=frame || Math.Abs(old-location)>.0001) {
                    frame=next;
                    Invalidate();
                }
            };
            Play(0);
        }
        void Play(int state) {
            mode=state;
            if(sheets[mode]==null) {
                using(var s=typeof(Companion).Assembly.GetManifestResourceStream(names[mode]+".png"))
                using(var img=Image.FromStream(s)) sheets[mode]=new Bitmap(img);
            }
            tick.Interval=mode==0 ? 50 : 15;
            tick.Enabled=Visible;
            frame=0;
            clock.Restart();
            Invalidate();
        }
        protected override void OnVisibleChanged(EventArgs e) {
            base.OnVisibleChanged(e);
            tick.Enabled=Visible;
        }
        public void Run() { location=target=0; Play(2); }
        public void Advance(int percent) { target=percent/100.0; }
        public void Finish(bool ok) { location=target=ok ? 1 : 0; Play(ok ? 3 : 0); }
        protected override void OnPaint(PaintEventArgs e) {
            int size=Math.Min(Height,Width);
            var rect=new Rectangle((int)((Width-size)*location),0,size,size);
            e.Graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(sheets[mode],rect,frame%12*192,frame/12*192,192,192,GraphicsUnit.Pixel);
        }
        protected override void Dispose(bool disposing) {
            if(disposing) {
                tick.Dispose();
                foreach(var b in sheets) if(b!=null) b.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
