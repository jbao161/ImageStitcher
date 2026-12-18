using ImageStitcher.Properties;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ImageStitcher
{
    public partial class Form_Crop : Form
    {
        public Point pntLocation;
        private MainWindow mainForm = null;

        public Form_Crop(MainWindow callingForm)
        { // https://stackoverflow.com/questions/1665533/communicate-between-two-windows-forms-in-c-sharp
            mainForm = callingForm as MainWindow;
            InitializeComponent();
        }

        public Image source_image;
        public int source_panel;

        public Form_Crop()
        {
            InitializeComponent();
            //Set crop control for each picturebox
        }

        public string sourcepath = "";
        public string tmpimgpath = "";
        public string editimgpath = "";
        private Panel imageMagickOverlay;
        private Label imageMagickOverlayLabel;

        public void Load_img(String img_path, int panelnum)
        {
            if (String.IsNullOrEmpty(sourcepath)) { sourcepath = img_path; } else { tmpimgpath = img_path; }
            if (source_image == null){
                using (Bitmap bm = new Bitmap(img_path))
                { // does not lock image file
                    source_image = new Bitmap(bm);
                }
            }
            source_panel = panelnum;
            if (System.IO.Path.GetExtension(img_path).ToLower().Equals(".gif"))
            {
                pictureBox1.ImageLocation = img_path;
            } else
            {
                pictureBox1.Image = source_image;
            }
            Update();
        }

        private void CheckBounds()
        { //https://social.msdn.microsoft.com/Forums/vstudio/en-US/aa5e617a-6955-47f5-8b8b-6839f38944ba/how-to-restrict-a-window-move-and-grow-within-screen-in-wpf?forum=wpf
            var height = System.Windows.SystemParameters.PrimaryScreenHeight;
            var width = System.Windows.SystemParameters.PrimaryScreenWidth;

            if (this.Left < 0)
                this.Left = 0;
            if (this.Top < 0)
                this.Top = 0;
            if (this.Top + this.Height > height)
                this.Top = (int)(height - this.Height);
            if (this.Left + this.Width > width)
                this.Left = (int)(width - this.Width);
        }

        private void resize_to_picturebox()
        { // resizes the crop form window on load to match the size of the source picture
            int[] cropWindowPositions = this.mainForm.getCropWindowPositions();
            int pblw, pblh, pbll, pblt, pbrw, pbrh, pbrl, pbrt;
            pblw = cropWindowPositions[0];
            pblh = cropWindowPositions[1];
            pbll = cropWindowPositions[2];
            pblt = cropWindowPositions[3];
            pbrw = cropWindowPositions[4];
            pbrh = cropWindowPositions[5];
            pbrl = cropWindowPositions[6];
            pbrt = cropWindowPositions[7];
            int targetpicturebox = cropWindowPositions[8];
            if (targetpicturebox == 0)
            {
                this.Left = pbll;
                this.Top = pblt;

                if (this.mainForm.numberofimagepanels == 2)
                {
                    this.Width = pblw;
                    this.Height = pblh;
                }
            }
            if (targetpicturebox == 1)
            {
                this.Left = pbrl;
                this.Top = pbrt;
                this.Width = pbrw;
                this.Height = pbrh;
            }
        }

        private void form_crop_load(object sender, EventArgs e)
        {
            pntLocation.X -= this.Size.Width / 2;
            pntLocation.Y -= this.Size.Height;
            this.Location = pntLocation;
            CheckBounds();

            //pictureBox1.Image = source_image; // already handled in image load
            resize_to_picturebox();

            checkBox_overwrite.Checked = Settings.Default.CropOverwrite;

            DarkModeRefresh();
        }

        private Size GetDisplayedImageSize(PictureBox pictureBox)
        {
            Size containerSize = pictureBox.ClientSize;
            float containerAspectRatio = (float)containerSize.Height / (float)containerSize.Width;
            Size originalImageSize = pictureBox.Image.Size;
            float imageAspectRatio = (float)originalImageSize.Height / (float)originalImageSize.Width;

            Size result = new Size();
            if (containerAspectRatio > imageAspectRatio)
            {
                result.Width = containerSize.Width;
                result.Height = (int)(imageAspectRatio * (float)containerSize.Width);
            }
            else
            {
                result.Height = containerSize.Height;
                result.Width = (int)((1.0f / imageAspectRatio) * (float)containerSize.Height);
            }
            return result;
        }

        private int xUp, yUp, xDown, yDown;
        private Rectangle rectCropArea;
        private Rectangle mRect;

        private void pictureBox1_MouseUp(object sender, MouseEventArgs e)
        {
            var coordinates = pictureBox1.PointToClient(Cursor.Position);
            xUp = coordinates.X;
            yUp = coordinates.Y;

            Rectangle rec = new Rectangle(Math.Min(xDown, xUp), Math.Min(yUp, yDown), Math.Abs(xUp - xDown), Math.Abs(yUp - yDown));

            using (Pen pen = new Pen(Color.Green, 2))
            {
                pictureBox1.CreateGraphics().DrawRectangle(pen, rec);
            }

            Size pbsize = GetDisplayedImageSize(pictureBox1);

            double xscale, yscale;
            xscale = (double)source_image.Width / (double)pbsize.Width;
            yscale = (double)source_image.Height / (double)pbsize.Height;

            int scaledwidth = Math.Abs(xUp - xDown);
            int scaledheight = Math.Abs(yUp - yDown);
            scaledwidth = (int)(Math.Abs(xUp - xDown) * xscale);
            scaledheight = (int)(Math.Abs(yUp - yDown) * yscale);

            int offsetxDown = xDown;
            int offsetyDown = yDown;

            if (source_image.Height > source_image.Width)
            {
                offsetxDown = xDown - (int)((double)(source_image.Width - pbsize.Width) * 0.5);
            }
            if (source_image.Height < source_image.Width)
            {
                offsetyDown = yDown - (int)((double)(source_image.Height - pbsize.Height) * 0.5);
            }

            int offsetxUp = xUp - (int)((double)(source_image.Width - pbsize.Width) * 0.5);
            int offsetyUp = yUp - (int)((double)(source_image.Height - pbsize.Height) * 0.5);

            //rectCropArea = new Rectangle(offsetxDown, offsetyDown, scaledwidth, scaledheight);
            // allow crop area to be dragged from any corner, always start rectangle from top left corner
            rectCropArea = new Rectangle(Math.Min(xUp, xDown), Math.Min(yUp, yDown), Math.Abs(xUp - xDown), Math.Abs(yUp - yDown));
        }

        private void pictureBox1_MouseDown(object sender, MouseEventArgs e)
        {
            pictureBox1.Invalidate();
            var coordinates = pictureBox1.PointToClient(Cursor.Position);
            xDown = coordinates.X;
            yDown = coordinates.Y;

            mRect = new Rectangle(e.X, e.Y, 0, 0);
        }

        private void button_save_Click(object sender, EventArgs e)
        {
            if (mainForm.check_if_animated_gif(sourcepath))
            {
                if (String.Equals(tmpimgpath, sourcepath)) { return; }
                mainForm.SaveGifImage(tmpimgpath, sourcepath, checkBox_overwrite.Checked);
            }
            else
            {
                this.mainForm.cropSaveImage(checkBox_overwrite.Checked, source_panel);
            }
            editimgpath = "";
        }

        private void Form_Crop_FormClosing(object sender, FormClosingEventArgs e)
        {
            Settings.Default.CropOverwrite = checkBox_overwrite.Checked;
            Settings.Default.Save();
        }

        //check if mouse is down and being draged, then draw rectangle
        private void pictureBox1_MouseMove(object sender, MouseEventArgs e)
        {
            var coordinates = pictureBox1.PointToClient(Cursor.Position);
            xUp = coordinates.X;
            yUp = coordinates.Y;

            if (e.Button == MouseButtons.Left)
            {
                mRect = new Rectangle(Math.Min(xDown, xUp), Math.Min(yUp, yDown), Math.Abs(xUp - xDown), Math.Abs(yUp - yDown));
                pictureBox1.Invalidate();
            }
        }

        private void pictureBox1_Paint(object sender, PaintEventArgs e)
        {
            using (Pen pen = new Pen(Color.Green, 2))
            {
                e.Graphics.DrawRectangle(pen, mRect);
            }
        }
        private void btnCrop_Click(object sender, EventArgs e)
        {

            try
            {
                string currentimagepath = sourcepath;
                Image currentimage = source_image;
                if (!String.IsNullOrEmpty(editimgpath))
                {
                    using (Bitmap bm = new Bitmap(editimgpath))
                    { // does not lock image file
                        currentimage = new Bitmap(bm);
                    }
                    currentimagepath = editimgpath;
                }
                //Prepare a new Bitmap on which the cropped image will be drawn
                Bitmap CurrentPictureboxImage = new Bitmap(currentimage, currentimage.Width, currentimage.Height);

                ZoomFactor zoomHelper = new ZoomFactor();

                RectangleF currentSelection = rectCropArea;
                RectangleF bitmapRectt = zoomHelper.TranslateZoomSelection(currentSelection, pictureBox1.Size, CurrentPictureboxImage.Size);
                RectangleF bitmapRect = zoomHelper.ConstrainCropAreaToImage(bitmapRectt, CurrentPictureboxImage.Size);

                    // crop video command example ffmpeg - i input.gif - vf "crop=640:480:0:0" output.gif
                    int cropAreaWidth = (int)bitmapRect.Width;
                    int cropAreaHeight = (int)bitmapRect.Height;
                    int cropAreaLeft = (int)bitmapRect.Left;
                    int cropAreaTop = (int)bitmapRect.Top;
                    string outputvisibility = "/C ";
                // use "/C "+ for cmd.exe to close automatically "/K "+ for cmd.exe to stay open and view ffmpeg output

                string imgext = System.IO.Path.GetExtension(currentimagepath);

                string tmpgifname = DateTime.Now.ToString("yyyy_MM_dd_HHmmssfff") + " tmpimg"+ $"{imgext}";
                    var tmpgifpath = mainForm.tmpAppDataPath + tmpgifname;

                    string cropgifcommand = "";
                // cmd for ffmpeg. quality is bad
                //cropgifcommand = $"ffmpeg -i \"{sourcepath}\" -vf \"crop={cropAreaWidth}:{cropAreaHeight}:{cropAreaLeft}:{cropAreaTop}\" \"{tmpgifpath}\"";
                // cmd for imagemagick. good quality
                double filesizemb = new System.IO.FileInfo(currentimagepath).Length/1024.0;
                double animatedgifminfilesize = 1.0;
                string ifgifimagecmd = "";
                if (imgext == ".gif" && filesizemb > animatedgifminfilesize) ifgifimagecmd = " +repage -layers optimize";
                    cropgifcommand = $"magick \"{currentimagepath}\" -coalesce -crop {cropAreaWidth}X{cropAreaHeight}+{cropAreaLeft}+{cropAreaTop}{ifgifimagecmd} \"{tmpgifpath}\"";
                    string arg = outputvisibility + cropgifcommand;
                    Process proc = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = arg,
                            UseShellExecute = false,
                            CreateNoWindow = true
                        }
                    };

                    proc.Start();
                    proc.WaitForExit();

                    pictureBox1.ImageLocation = tmpgifpath;
                    mainForm.LoadImage(source_panel,tmpgifpath);
                    tmpimgpath = tmpgifpath;
                    editimgpath = tmpgifpath;
                mRect = new Rectangle(0,0,0,0);
                pictureBox1.Invalidate();
            }
            catch (Exception ex)
            {
            }
        }

        

        private void button_blurcrop_Click(object sender, EventArgs e)
        {
            try
            {
                string blurlevel = "15";
                int number;
                bool success = int.TryParse(textBox_blurLevel.Text, out number);
                if (success) blurlevel = textBox_blurLevel.Text;

                string currentimagepath = sourcepath;
                Image currentimage = source_image;
                if (!String.IsNullOrEmpty(editimgpath))
                {
                    using (Bitmap bm = new Bitmap(editimgpath))
                    { // does not lock image file
                        currentimage = new Bitmap(bm);
                    }
                    currentimagepath = editimgpath;
                }

                //Prepare a new Bitmap on which the cropped image will be drawn
                Bitmap CurrentPictureboxImage = new Bitmap(currentimage, currentimage.Width, currentimage.Height);
                string ext = System.IO.Path.GetExtension(currentimagepath);
                ZoomFactor zoomHelper = new ZoomFactor();

                RectangleF currentSelection = rectCropArea;
                RectangleF bitmapRectt = zoomHelper.TranslateZoomSelection(currentSelection, pictureBox1.Size, CurrentPictureboxImage.Size);
                RectangleF bitmapRect = zoomHelper.ConstrainCropAreaToImage(bitmapRectt, CurrentPictureboxImage.Size);

                int cropAreaWidth = (int)bitmapRect.Width;
                int cropAreaHeight = (int)bitmapRect.Height;
                int cropAreaLeft = (int)bitmapRect.Left;
                int cropAreaTop = (int)bitmapRect.Top;

                string outputvisibility = "/C ";

                    string tmpgifname = DateTime.Now.ToString("yyyy_MM_dd_HHmmssfff") + " tmpblur"+ ext;
                    var tmpgifpath = mainForm.tmpAppDataPath + tmpgifname;

                    string cropgifcommand = "";
                    // cmd for imagemagick. good quality
                    cropgifcommand = $"magick \"{currentimagepath}\" -region  {cropAreaWidth}X{cropAreaHeight}+{cropAreaLeft}+{cropAreaTop} -blur 0x{blurlevel} +region \"{tmpgifpath}\"";
                    string arg = outputvisibility + cropgifcommand;
                    Process proc = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = arg,
                            UseShellExecute = false,
                            CreateNoWindow = true
                        }
                    };

                    proc.Start();
                    proc.WaitForExit();

                    pictureBox1.ImageLocation = tmpgifpath;
                    mainForm.LoadImage(source_panel, tmpgifpath);
                    tmpimgpath = tmpgifpath;
                    editimgpath = tmpgifpath;
            }
            catch (Exception ex)
            {
            }
        }
        private void ShowImageMagickOverlay()
        {
            if (imageMagickOverlay == null)
            {
                imageMagickOverlay = new Panel
                {
                    BackColor = Color.FromArgb(180, Color.Black),
                    Visible = false
                };

                imageMagickOverlayLabel = new Label
                {
                    Text = "Pixelating image…",
                    ForeColor = Color.White,
                    BackColor = Color.Transparent,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 12, FontStyle.Bold)
                };

                imageMagickOverlay.Controls.Add(imageMagickOverlayLabel);
                pictureBox1.Controls.Add(imageMagickOverlay);
            }

            imageMagickOverlay.Bounds = pictureBox1.ClientRectangle;
            imageMagickOverlay.BringToFront();
            imageMagickOverlay.Visible = true;
            imageMagickOverlayLabel.Text = "Pixelating image…";
        }

        private void HideImageMagickOverlay()
        {
            if (imageMagickOverlay != null)
                imageMagickOverlay.Visible = false;
        }
        private async void button_pixelate_Click(object sender, EventArgs e)
        {
            try
            {
                int image_height = source_image.Height;
                int image_width = source_image.Width;
                double image_area = image_height * image_width;
                Debug.Print(image_area.ToString());
                double proportionalPixelRatio = 100000;
                double minPixelLevel = 20;
                double proportionalpixlevel = image_area / proportionalPixelRatio+ minPixelLevel;
                Debug.Print(proportionalpixlevel.ToString());
                string resize = "4";
                string pixpercentage = "2500";
                double number = proportionalpixlevel;
                bool success = double.TryParse(textBox_pixelateLevel.Text, out number);
                if (!success)
                {
                    number = proportionalpixlevel;
                }
                pixpercentage = ((double)number * 100.0).ToString("0.##");
                resize = (100.0 / (double)number).ToString("0.##");
                textBox_pixelateLevel.Text = number.ToString("0.##");
                string currentimagepath = sourcepath;
                Image currentimage = source_image;
                if (!String.IsNullOrEmpty(editimgpath))
                {
                    using (Bitmap bm = new Bitmap(editimgpath))
                    { // does not lock image file
                        currentimage = new Bitmap(bm);
                    }
                    currentimagepath = editimgpath;
                }
                //Prepare a new Bitmap on which the cropped image will be drawn
                Bitmap OriginalPictureboxImage = new Bitmap(currentimage, currentimage.Width, currentimage.Height);
                string ext = System.IO.Path.GetExtension(currentimagepath);
                ZoomFactor zoomHelper = new ZoomFactor();

                RectangleF currentSelection = rectCropArea;
                RectangleF bitmapRectt = zoomHelper.TranslateZoomSelection(currentSelection, pictureBox1.Size, OriginalPictureboxImage.Size);
                RectangleF bitmapRect = zoomHelper.ConstrainCropAreaToImage(bitmapRectt, OriginalPictureboxImage.Size);

                string cropAreaWidth = ((int)bitmapRect.Width).ToString();
                string cropAreaHeight = ((int)bitmapRect.Height).ToString();
                string cropAreaLeft = ((int)bitmapRect.Left).ToString();
                string cropAreaTop = ((int)bitmapRect.Top).ToString();

                string tmpgifname = DateTime.Now.ToString("yyyy_MM_dd_HHmmssfff") + " tmpPix" + ext;
                var tmpgifpath = mainForm.tmpAppDataPath + tmpgifname;

                var tmpPathPixAreaTarget = mainForm.tmpAppDataPath + DateTime.Now.ToString("yyyy_MM_dd_HHmmssfff") + " tmpPix1" + ext;
                var tmpPathPixAreaBackground = mainForm.tmpAppDataPath + DateTime.Now.ToString("yyyy_MM_dd_HHmmssfff") + " tmpPix2" + ext;
                string cropgifcommand = "";

                cropgifcommand = $"magick ^ " +
                    $"\"{currentimagepath}\"  ^" +
                    $"( +clone -scale {resize}% -scale {pixpercentage}%  ^" +
                    $" -crop {cropAreaWidth}X{cropAreaHeight}+{cropAreaLeft}+{cropAreaTop} +repage ) ^" +
                    $" -geometry +{cropAreaLeft}+{cropAreaTop} ^" +
                    $"-composite \"{tmpgifpath}\"";

                tmpgifname = DateTime.Now.ToString("yyyy_MM_dd_HHmmssfff")
                    + " tmpPix" + ext;
                tmpgifpath = Path.Combine(mainForm.tmpAppDataPath, tmpgifname);

                int width = int.Parse(cropAreaWidth);
                int height = int.Parse(cropAreaHeight);
                int left = int.Parse(cropAreaLeft);
                int top = int.Parse(cropAreaTop);

                if (IsAnimatedGif(currentimagepath))
                {
                    // This test branch uses 4% of the crop, as in the PowerShell test.
                    // Change 4% to control pixel size.
                    string tempDir = Path.Combine(
                        mainForm.tmpAppDataPath,
                        Guid.NewGuid().ToString("N"));

                    Directory.CreateDirectory(tempDir);

                    button_pixelate.Enabled = false;
                    ShowImageMagickOverlay();

                    try
                    {
                        // Capture values on the UI thread before starting background work.
                        string inputPath = currentimagepath;
                        string outputPath = tmpgifpath;
                        int x = left;
                        int y = top;
   

                        string delayOutput = RunMagickForOutput(
    Quote(currentimagepath) + " -format \"%T\\n\" info:");

                        int[] frameDelays = delayOutput
                            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(s => int.Parse(s.Trim(), CultureInfo.InvariantCulture))
                            .ToArray();

                        double pixelLevel = double.TryParse(
                        textBox_pixelateLevel.Text,
                        NumberStyles.Float,
                        CultureInfo.CurrentCulture,
                        out double parsedLevel)
                            ? parsedLevel
                            : proportionalpixlevel;

                        pixelLevel = Math.Max(1, pixelLevel);

                        resize = (100.0 / pixelLevel).ToString(
                            "0.##",
                            CultureInfo.InvariantCulture);
                                                                                            
                        string framePattern = Path.Combine(tempDir, "frame-%04d.png");
                        await Task.Run(() =>
                            {
                            RunMagick(
                                Quote(currentimagepath) + " -coalesce " + Quote(framePattern));

                            string[] frames = Directory.GetFiles(tempDir, "frame-*.png")
                                                        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                                                        .ToArray();

                            if (frames.Length == 0)
                                throw new InvalidOperationException("ImageMagick did not extract any GIF frames.");

                            var processedFrames = new List<string>();

                            foreach (string frame in frames)
                            {
                                string outputFrame = Path.Combine(
                                    tempDir,
                                    "pixelated-" + Path.GetFileName(frame));

                                    string args =
                                    Quote(frame) +
                                    " ( " + Quote(frame) +
                                    " -crop " + width + "x" + height + "+" + x + "+" + y +
                                    " +repage -filter point -resize " + resize + "%" +
                                    " -filter point -resize " + width + "x" + height + "!" +
                                    " ) -geometry +" + x + "+" + y +
                                    " -compose over -composite " + Quote(outputFrame);

                                    RunMagick(args);
                                processedFrames.Add(outputFrame);
                            }
                            if (frameDelays.Length != processedFrames.Count)
                                throw new InvalidOperationException("Could not match GIF frame delays to processed frames.");

                            var rebuildArgs = new StringBuilder();

                            for (int i = 0; i < processedFrames.Count; i++)
                            {
                                // GIF delays are in centiseconds. Preserve the source delay,
                                // using 1 centisecond if the source delay is zero.
                                int delay = Math.Max(1, frameDelays[i]);

                                rebuildArgs.Append("-delay ")
                                           .Append(delay.ToString(CultureInfo.InvariantCulture))
                                           .Append(' ')
                                           .Append(Quote(processedFrames[i]))
                                           .Append(' ');
                            }

                            rebuildArgs.Append("-loop 0 ")
                                       .Append(Quote(tmpgifpath));

                            RunMagick(rebuildArgs.ToString());
                            });
                            // Back on the UI thread after await: update the displayed image.
                            pictureBox1.ImageLocation = outputPath;
                            mainForm.LoadImage(source_panel, outputPath);
                            tmpimgpath = outputPath;
                            editimgpath = outputPath;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            "Pixelation failed: " + ex.Message,
                            "ImageMagick",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                    finally
                    {
                        HideImageMagickOverlay();
                        button_pixelate.Enabled = true;
                        try { Directory.Delete(tempDir, true); }
                        catch { /* Temporary-file cleanup should not hide the main result. */ }
                    }
                }
                else
                {
                    // Keep your existing still-image pixelation command here.
                    // Use tmpgifpath as its output path.
                    cropgifcommand =
                        "magick " + Quote(currentimagepath) +
                        " ( +clone -scale " + resize + "% -scale " + pixpercentage + "%" +
                        " -crop " + width + "x" + height + "+" + left + "+" + top +
                        " +repage ) -geometry +" + left + "+" + top +
                        " -composite " + Quote(tmpgifpath);

                    RunMagick(cropgifcommand.Substring("magick ".Length));
                }

                pictureBox1.ImageLocation = tmpgifpath;
                mainForm.LoadImage(source_panel, tmpgifpath);
                tmpimgpath = tmpgifpath;
                editimgpath = tmpgifpath;


                pictureBox1.ImageLocation = tmpgifpath;
                mainForm.LoadImage(source_panel, tmpgifpath);
                tmpimgpath = tmpgifpath;
                editimgpath = tmpgifpath;
            }
            catch (Exception ex)
            {
            }
        }

        private void button_blackbar_Click(object sender, EventArgs e)
        {
            try
            {
                string currentimagepath = sourcepath;
                Image currentimage = source_image;
                if (!String.IsNullOrEmpty(editimgpath))
                {
                    using (Bitmap bm = new Bitmap(editimgpath))
                    { // does not lock image file
                        currentimage = new Bitmap(bm);
                    }
                    currentimagepath = editimgpath;
                }
                //Prepare a new Bitmap on which the cropped image will be drawn
                Bitmap OriginalPictureboxImage = new Bitmap(currentimage, currentimage.Width, currentimage.Height);
                string ext = System.IO.Path.GetExtension(currentimagepath);
                ZoomFactor zoomHelper = new ZoomFactor();

                RectangleF currentSelection = rectCropArea;
                RectangleF bitmapRectt = zoomHelper.TranslateZoomSelection(currentSelection, pictureBox1.Size, OriginalPictureboxImage.Size);
                RectangleF bitmapRect = zoomHelper.ConstrainCropAreaToImage(bitmapRectt, OriginalPictureboxImage.Size);

                int cropAreaWidth = (int)bitmapRect.Width;
                int cropAreaHeight = (int)bitmapRect.Height;
                int cropAreaLeft = (int)bitmapRect.Left;
                int cropAreaTop = (int)bitmapRect.Top;

                string outputvisibility = "/C ";

                string tmpgifname = DateTime.Now.ToString("yyyy_MM_dd_HHmmssfff") + " tmpblur" + ext;
                var tmpgifpath = mainForm.tmpAppDataPath + tmpgifname;

                string cropgifcommand = "";
                // cmd for imagemagick. good quality
                cropgifcommand = $"magick \"{currentimagepath}\" -region  {cropAreaWidth}X{cropAreaHeight}+{cropAreaLeft}+{cropAreaTop} -fill black +opaque +region \"{tmpgifpath}\"";
                string arg = outputvisibility + cropgifcommand;
                Process proc = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = arg,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                proc.Start();
                proc.WaitForExit();

                pictureBox1.ImageLocation = tmpgifpath;
                mainForm.LoadImage(source_panel, tmpgifpath);
                tmpimgpath = tmpgifpath;
                editimgpath = tmpgifpath;
            }
            catch (Exception ex)
            {
            }
        }




        private void button_crop_cancel_Click(object sender, EventArgs e)
        {
            editimgpath = "";
            this.Close();
        }

        private void button_revert_Click(object sender, EventArgs e)
        {
            if (mainForm.check_if_animated_gif(sourcepath))
            {
                mainForm.ReloadPanel(source_panel);
                tmpimgpath = sourcepath;
                //rectCropArea = new Rectangle(0,0, source_image.Width, source_image.Height);
            } else {
                mainForm.LoadImage(source_panel, source_image);
            }
            editimgpath = "";
            pictureBox1.Visible = true;
            Load_img(sourcepath, source_panel);

            //pictureBox1.Image = source_image;
        }

        private void DarkModeRefresh()
        {
            if (Settings.Default.DarkMode == true)
            {
                Color darkcolor = (Color)System.Drawing.ColorTranslator.FromHtml(Settings.Default.DarkModeColor);
                Color darkaccentcolor = (Color)System.Drawing.ColorTranslator.FromHtml(Settings.Default.DarkModeColorAccent);

                this.BackColor = darkaccentcolor;

                Color darkcolortext = (Color)System.Drawing.ColorTranslator.FromHtml(Settings.Default.DarkModeColorText);

                foreach (Control subC in panel1.Controls)
                {
                    subC.BackColor = darkaccentcolor;
                    subC.ForeColor = darkcolortext;

                    if (subC is Button)
                    {
                        ((Button)subC).FlatStyle = FlatStyle.Flat;
                        ((Button)subC).FlatAppearance.BorderColor = darkcolor;
                        ((Button)subC).ForeColor = darkcolortext;
                    }
                }
                DarkTitleBarClass.UseImmersiveDarkMode(Handle, true);
            }
            if (Settings.Default.DarkMode == false)
            {
                Color lightbackground = SystemColors.Control;
                this.BackColor = lightbackground;
                foreach (Control subC in panel1.Controls)
                {
                    subC.BackColor = lightbackground;
                    subC.ForeColor = Color.Black;

                    if (subC is Button)
                    {
                        ((Button)subC).FlatStyle = FlatStyle.Standard;
                        ((Button)subC).FlatAppearance.BorderColor = SystemColors.Control;
                    }
                }
                DarkTitleBarClass.UseImmersiveDarkMode(Handle, false);
                this.BackColor = SystemColors.Control;
            }
        }
        private static bool IsAnimatedGif(string path)
        {
            if (!string.Equals(Path.GetExtension(path), ".gif",
                               StringComparison.OrdinalIgnoreCase))
                return false;

            using (Image image = Image.FromFile(path))
            {
                Guid timeDimension = FrameDimension.Time.Guid;

                bool hasTimeDimension = image.FrameDimensionsList
                                             .Contains(timeDimension);

                return hasTimeDimension &&
                       image.GetFrameCount(FrameDimension.Time) > 1;
            }
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }
        private static string RunMagickForOutput(string arguments)
        {
            using (var process = new Process())
            {
                process.StartInfo = new ProcessStartInfo
                {
                    FileName = "magick",
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                process.Start();

                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (process.ExitCode != 0)
                    throw new InvalidOperationException("ImageMagick failed: " + error);

                return output;
            }
        }

        private static void RunMagick(string arguments)
        {
            using (var process = new Process())
            {
                process.StartInfo = new ProcessStartInfo
                {
                    FileName = "magick",
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true
                };

                process.Start();

                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (process.ExitCode != 0)
                    throw new InvalidOperationException(
                        "ImageMagick failed: " + error);
            }
        }
    }
}