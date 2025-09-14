using System;
using System.Drawing;

namespace ImageEditor
{
    public static class ImageProcessor
    {
        private static byte[] BmpToArray(Bitmap source)
        {
            var result = new byte[source.Width * source.Height * 3];
            for (int i = 0; i < source.Width; i++)
            {
                for (int j = 0; j < source.Height; j++)
                {
                    Color pixel = source.GetPixel(i, j);
                    result[3 * (j * source.Width + i) + 0] = pixel.R;
                    result[3 * (j * source.Width + i) + 1] = pixel.G;
                    result[3 * (j * source.Width + i) + 2] = pixel.B;
                }
            }
            return result;
        }

        private static Bitmap ArrayToBmp(byte[] source, int width, int height)
        {
            var result = new Bitmap(width, height);
            for (int i = 0; i < width; i++)
            {
                for (int j = 0; j < height; j++)
                {
                    int position = 3 * (j * width + i);
                    result.SetPixel(i, j, Color.FromArgb(source[position + 0],
                                                        source[position + 1],
                                                        source[position + 2]));
                }
            }
            return result;
        }

        static int RgbRange(int value)
        {
            if (value < 0)
            {
                value = 0;
            }
            else
            {
                if (value > 255)
                {
                    value = 255;
                }
            }
            return value;
        }

        public static Bitmap ApplyKernelFilter(Bitmap source, int[,] kernel)
        {
            byte[] src = BmpToArray(source);
            byte[] res = new byte[src.Length];

            int kernelWidth = kernel.GetLength(0);
            int kernelHeight = kernel.GetLength(1);
            int kernelRadiusX = kernelWidth / 2;
            int kernelRadiusY = kernelHeight / 2;

            for (int i = 0; i < source.Width; i++)
            {
                for (int j = 0; j < source.Height; j++)
                {
                    int r = 0, g = 0, b = 0;

                    for (int n = -kernelRadiusX; n <= kernelRadiusX; n++)
                    {
                        for (int m = -kernelRadiusY; m <= kernelRadiusY; m++)
                        {
                            if (i + n < 0 || i + n >= source.Width ||
                                j + m < 0 || j + m >= source.Height)
                                continue;

                            int pixelPos = 3 * (source.Width * (j + m) + (i + n));
                            int kernelVal = kernel[n + kernelRadiusX, m + kernelRadiusY];

                            r += src[pixelPos + 0] * kernelVal;
                            g += src[pixelPos + 1] * kernelVal;
                            b += src[pixelPos + 2] * kernelVal;
                        }
                    }

                    r = RgbRange(r);
                    g = RgbRange(g);
                    b = RgbRange(b);

                    int outputPos = 3 * (source.Width * j + i);
                    res[outputPos + 0] = (byte)r;
                    res[outputPos + 1] = (byte)g;
                    res[outputPos + 2] = (byte)b;
                }
            }

            return ArrayToBmp(res, source.Width, source.Height);
        }

        public static Bitmap ApplyKernelFilter(Bitmap source, double[,] kernel)
        {
            byte[] src = BmpToArray(source);
            byte[] res = new byte[src.Length];

            int kernelWidth = kernel.GetLength(0);
            int kernelHeight = kernel.GetLength(1);
            int kernelRadiusX = kernelWidth / 2;
            int kernelRadiusY = kernelHeight / 2;

            for (int i = 0; i < source.Width; i++)
            {
                for (int j = 0; j < source.Height; j++)
                {
                    double r = 0, g = 0, b = 0;
                    double weightSum = 0;

                    for (int n = -kernelRadiusX; n <= kernelRadiusX; n++)
                    {
                        for (int m = -kernelRadiusY; m <= kernelRadiusY; m++)
                        {
                            if (i + n < 0 || i + n >= source.Width ||
                                j + m < 0 || j + m >= source.Height)
                                continue;

                            int pixelPos = 3 * (source.Width * (j + m) + (i + n));
                            double weight = kernel[n + kernelRadiusX, m + kernelRadiusY];

                            r += src[pixelPos + 0] * weight;
                            g += src[pixelPos + 1] * weight;
                            b += src[pixelPos + 2] * weight;
                            weightSum += weight;
                        }
                    }

                    r /= weightSum;
                    g /= weightSum;
                    b /= weightSum;

                    int outputPos = 3 * (source.Width * j + i);
                    res[outputPos + 0] = (byte)RgbRange((int)Math.Round(r));
                    res[outputPos + 1] = (byte)RgbRange((int)Math.Round(g));
                    res[outputPos + 2] = (byte)RgbRange((int)Math.Round(b));
                }
            }

            return ArrayToBmp(res, source.Width, source.Height);
        }

        public static Bitmap FilterImage(Bitmap source)
        {
            int[,] matrix = new int[3, 3] { { 0, -1, 0 }, { -1, 5, -1 }, { 0, -1, 0 } };
            return ApplyKernelFilter(source, matrix);
        }

        public static Bitmap GaussianBlur(Bitmap source)
        {
            double[,] kernel = {
                { 0.003765, 0.015019, 0.023792, 0.015019, 0.003765 },
                { 0.015019, 0.059912, 0.094907, 0.059912, 0.015019 },
                { 0.023792, 0.094907, 0.150342, 0.094907, 0.023792 },
                { 0.015019, 0.059912, 0.094907, 0.059912, 0.015019 },
                { 0.003765, 0.015019, 0.023792, 0.015019, 0.003765 }
            };
            return ApplyKernelFilter(source, kernel);
        }

        public static Bitmap LaplaceEdgeDetection(Bitmap source)
        {
            int[,] laplaceKernel = {
                {  0, -1,  0 },
                { -1,  4, -1 },
                {  0, -1,  0 }
            };
            return ApplyKernelFilter(source, laplaceKernel);
        }
    }
}