using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using static ImageEditor.ImageProcessor;

namespace ImageEditor
{
    public partial class MainForm : Form
    {
        private Bitmap _sourceImage;
        private Stack<Bitmap> _undoStack = new Stack<Bitmap>();
        private Stack<Bitmap> _redoStack = new Stack<Bitmap>();
        private string _currentImagePath;
        private bool _isImageModified;
        private bool _isProcessing = false;

        public MainForm()
        {
            InitializeComponent();
            InitializeUI();
        }

        private void InitializeUI()
        {
            pictureBox.Visible = false;
            imageMenuItem.Enabled = false;
            saveAsMenuItem.Enabled = false;
            saveToolStripMenuItem.Enabled = false;
            undoToolStripMenuItem.Enabled = false;
            redoToolStripMenuItem.Enabled = false;

            // Set up hotkeys
            undoToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.Z;
            redoToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.Y;
            saveToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.S;
        }

        private void openFileMenuItem_Click(object sender, EventArgs e)
        {
            openFileDialog.Filter = "Изображения (*.bmp; *.jpeg; *.jpg; *.png)|*.bmp; *.jpeg; *.jpg; *.png";
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                OpenImage(openFileDialog.FileName);
            }
        }

        private void OpenImage(string filePath)
        {
            try
            {
                _sourceImage?.Dispose();
                pictureBox.Image?.Dispose();

                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    _sourceImage = new Bitmap(fs);
                    _currentImagePath = filePath;

                    pictureBox.Image = new Bitmap(_sourceImage);
                    pictureBox.SizeMode = PictureBoxSizeMode.AutoSize;

                    this.Width = pictureBox.Width + 40;
                    this.Height = pictureBox.Height + 77;
                    this.CenterToScreen();

                    pictureBox.Visible = true;
                    imageMenuItem.Enabled = true;
                    saveAsMenuItem.Enabled = true;
                    saveToolStripMenuItem.Enabled = true;

                    _undoStack.Clear();
                    _redoStack.Clear();
                    _isImageModified = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии файла: {ex.Message}", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void saveAsMenuItem_Click(object sender, EventArgs e)
        {
            SaveImageAs();
        }

        private void SaveImageAs()
        {
            saveFileDialog.Filter = "Изображение BMP|*.bmp|Изображение JPEG|*.jpeg|Изображение JPG|*.jpg|Изображение PNG|*.png";
            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    ImageFormat format = ImageFormat.Png;
                    switch (saveFileDialog.FilterIndex)
                    {
                        case 1: format = ImageFormat.Bmp; break;
                        case 2: case 3: format = ImageFormat.Jpeg; break;
                        case 4: format = ImageFormat.Png; break;
                    }

                    using (FileStream fs = new FileStream(saveFileDialog.FileName, FileMode.Create))
                    {
                        pictureBox.Image.Save(fs, format);
                    }

                    _currentImagePath = saveFileDialog.FileName;
                    _isImageModified = false;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при сохранении файла: {ex.Message}", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void exitMenuItem_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void ApplyImageOperation(Func<Bitmap, Bitmap> operation)
        {
            if (_sourceImage == null || _isProcessing) return;

            _undoStack.Push(new Bitmap(pictureBox.Image));
            _redoStack.Clear();

            _isProcessing = true;
            try
            {
                var result = operation(_sourceImage);
                pictureBox.Image?.Dispose();
                _sourceImage?.Dispose();
                pictureBox.Image = result;
                _sourceImage = result;
                _isImageModified = true;
                undoToolStripMenuItem.Enabled = true;
            }
            finally
            {
                _isProcessing = false;
            }
        }

        private void filterMenuItem_Click(object sender, EventArgs e)
        {
            ApplyImageOperation(ImageProcessor.FilterImage);
        }

        private void blurToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ApplyImageOperation(ImageProcessor.GaussianBlur);
        }

        private void laplaceEdgingToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ApplyImageOperation(ImageProcessor.LaplaceEdgeDetection);
        }

        private void Undo()
        {
            if (_undoStack.Count == 0) return;

            _redoStack.Push(new Bitmap(pictureBox.Image));

            var prevState = _undoStack.Pop();
            pictureBox.Image?.Dispose();
            _sourceImage?.Dispose();
            pictureBox.Image = prevState;
            _sourceImage = prevState;

            redoToolStripMenuItem.Enabled = _redoStack.Count > 0;
            undoToolStripMenuItem.Enabled = _undoStack.Count > 0;
        }

        private void undoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Undo();
        }

        private void Redo()
        {
            if (_redoStack.Count == 0) return;

            _undoStack.Push(new Bitmap(pictureBox.Image));

            var nextState = _redoStack.Pop();
            pictureBox.Image?.Dispose();
            _sourceImage?.Dispose();
            pictureBox.Image = nextState;
            _sourceImage = nextState;

            redoToolStripMenuItem.Enabled = _redoStack.Count > 0;
            undoToolStripMenuItem.Enabled = _undoStack.Count > 0;
        }

        private void redoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Redo();
        }

        private void saveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SaveImage();
        }

        private void SaveImage()
        {
            if (_sourceImage == null) return;

            if (!string.IsNullOrEmpty(_currentImagePath))
            {
                try
                {
                    ImageFormat format;
                    string extension = Path.GetExtension(_currentImagePath).ToLower();
                    switch (extension)
                    {
                        case ".bmp": format = ImageFormat.Bmp; break;
                        case ".jpg": case ".jpeg": format = ImageFormat.Jpeg; break;
                        case ".png": format = ImageFormat.Png; break;
                        default: format = ImageFormat.Png; break;
                    }

                    string tempFilePath = Path.Combine(Path.GetDirectoryName(_currentImagePath),
                        "temp_" + Path.GetFileName(_currentImagePath));

                    using (FileStream fs = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write))
                    {
                        _sourceImage.Save(fs, format);
                    }

                    if (File.Exists(_currentImagePath))
                    {
                        File.Delete(_currentImagePath);
                    }

                    File.Move(tempFilePath, _currentImagePath);
                    _isImageModified = false;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при сохранении файла: {ex.Message}", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                SaveImageAs();
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Z))
            {
                Undo();
                return true;
            }
            else if (keyData == (Keys.Control | Keys.Y))
            {
                Redo();
                return true;
            }
            else if (keyData == (Keys.Control | Keys.S))
            {
                SaveImage();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        
    }
}