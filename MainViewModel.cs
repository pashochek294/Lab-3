using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace InterpolationLab
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private const double StartX = 0.0;
        private const double EndX = 2.0 * Math.PI;

        private const double MinFuncY = -1.3;
        private const double MaxFuncY = 1.3;
        private const double MainCanvasWidth = 520.0;
        private const double MainCanvasHeight = 250.0;
        private const double ErrorCanvasWidth = 520.0;
        private const double ErrorCanvasHeight = 140.0;
        private const double CanvasMargin = 20.0;

        private const double MinStepLimit = 0.005;
        private const double MinErrorScale = 1e-6;
        private const double ErrorScaleReserve = 1.1;

        private const int LinearIndex = 0;
        private const int HermiteIndex = 1;

        private static readonly double[] NonUniformX = { 0.0, 0.5, 1.6, 2.3, 3.5, 4.2, 5.4, EndX };

        private readonly Interpolation[] _interpolators = new Interpolation[]
        {
            new LinearInterpolation(),
            new HermiteInterpolation()
        };

        private string _stepH1Text = "1,2";
        private string _stepH2Text = "0,05";
        private bool _isNonUniformMode = false;

        private bool _showExact = true;
        private bool _showNodes = true;
        private bool _showLinear = true;
        private bool _showHermite = true;

        private PointCollection _exactPoints = new PointCollection();
        private PointCollection _nodePoints = new PointCollection();
        private PointCollection _linearPoints = new PointCollection();
        private PointCollection _hermitePoints = new PointCollection();
        private PointCollection _linearErrorPoints = new PointCollection();
        private PointCollection _hermiteErrorPoints = new PointCollection();

        private string _errorMessage = "";
        private string _infoMessage = "";

        public event PropertyChangedEventHandler? PropertyChanged;

        public ICommand BuildCommand { get; }

        public MainViewModel()
        {
            BuildCommand = new RelayCommand(BuildCurves);
            BuildCurves();
        }

        public string StepH1Text
        {
            get { return _stepH1Text; }
            set { _stepH1Text = value; OnPropertyChanged(nameof(StepH1Text)); }
        }

        public string StepH2Text
        {
            get { return _stepH2Text; }
            set { _stepH2Text = value; OnPropertyChanged(nameof(StepH2Text)); }
        }

        public bool IsNonUniformMode
        {
            get { return _isNonUniformMode; }
            set
            {
                _isNonUniformMode = value;
                OnPropertyChanged(nameof(IsNonUniformMode));
                BuildCurves();
            }
        }

        public bool ShowExact
        {
            get { return _showExact; }
            set { _showExact = value; OnPropertyChanged(nameof(ShowExact)); }
        }

        public bool ShowNodes
        {
            get { return _showNodes; }
            set { _showNodes = value; OnPropertyChanged(nameof(ShowNodes)); }
        }

        public bool ShowLinear
        {
            get { return _showLinear; }
            set { _showLinear = value; OnPropertyChanged(nameof(ShowLinear)); }
        }

        public bool ShowHermite
        {
            get { return _showHermite; }
            set { _showHermite = value; OnPropertyChanged(nameof(ShowHermite)); }
        }

        public PointCollection ExactPoints
        {
            get { return _exactPoints; }
            set { _exactPoints = value; OnPropertyChanged(nameof(ExactPoints)); }
        }

        public PointCollection NodePoints
        {
            get { return _nodePoints; }
            set { _nodePoints = value; OnPropertyChanged(nameof(NodePoints)); }
        }

        public PointCollection LinearPoints
        {
            get { return _linearPoints; }
            set { _linearPoints = value; OnPropertyChanged(nameof(LinearPoints)); }
        }

        public PointCollection HermitePoints
        {
            get { return _hermitePoints; }
            set { _hermitePoints = value; OnPropertyChanged(nameof(HermitePoints)); }
        }

        public PointCollection LinearErrorPoints
        {
            get { return _linearErrorPoints; }
            set { _linearErrorPoints = value; OnPropertyChanged(nameof(LinearErrorPoints)); }
        }

        public PointCollection HermiteErrorPoints
        {
            get { return _hermiteErrorPoints; }
            set { _hermiteErrorPoints = value; OnPropertyChanged(nameof(HermiteErrorPoints)); }
        }

        public string ErrorMessage
        {
            get { return _errorMessage; }
            set { _errorMessage = value; OnPropertyChanged(nameof(ErrorMessage)); }
        }

        public string InfoMessage
        {
            get { return _infoMessage; }
            set { _infoMessage = value; OnPropertyChanged(nameof(InfoMessage)); }
        }

        public void BuildCurves()
        {
            if (!TryReadDouble(StepH1Text, out double h1) || !TryReadDouble(StepH2Text, out double h2))
            {
                SetErrorState("Помилка: введіть числа у поля h1 та h2.");
                return;
            }

            if (h1 <= 0 || h2 <= 0)
            {
                SetErrorState("Помилка: кроки h1 та h2 мають бути додатними.");
                return;
            }

            if (h2 >= h1)
            {
                SetErrorState("Помилка: крок h2 має бути меншим за h1 (h2 < h1).");
                return;
            }

            if (h1 > EndX - StartX)
            {
                SetErrorState("Помилка: h1 не може бути більшим за довжину відрізка (2π ≈ 6,28).");
                return;
            }

            if (h2 < MinStepLimit)
            {
                SetErrorState("Помилка: h2 не може бути меншим за 0,005.");
                return;
            }

            try
            {
                PointD[] nodes = CreateSupportPoints(h1);

                int count = (int)Math.Ceiling((EndX - StartX) / h2) + 1;
                PointD[][] interpolated = new PointD[_interpolators.Length][];

                for (int m = 0; m < _interpolators.Length; m++)
                {
                    interpolated[m] = new PointD[count];

                    for (int k = 0; k < count; k++)
                    {
                        double x = Math.Min(StartX + k * h2, EndX);
                        double y = _interpolators[m].Calculate(nodes, x);
                        interpolated[m][k] = new PointD(x, y);
                    }
                }

                PointD[] exact = new PointD[count];
                PointD[] linearErrors = new PointD[count];
                PointD[] hermiteErrors = new PointD[count];
                double maxLinearError = 0.0;
                double maxHermiteError = 0.0;

                for (int k = 0; k < count; k++)
                {
                    double x = interpolated[LinearIndex][k].X;
                    double exactY = TestFunction(x);
                    exact[k] = new PointD(x, exactY);

                    double linearError = Math.Abs(exactY - interpolated[LinearIndex][k].Y);
                    double hermiteError = Math.Abs(exactY - interpolated[HermiteIndex][k].Y);

                    linearErrors[k] = new PointD(x, linearError);
                    hermiteErrors[k] = new PointD(x, hermiteError);

                    maxLinearError = Math.Max(maxLinearError, linearError);
                    maxHermiteError = Math.Max(maxHermiteError, hermiteError);
                }

                double errorScale = Math.Max(Math.Max(maxLinearError, maxHermiteError), MinErrorScale);
                double maxErrorY = errorScale * ErrorScaleReserve;

                NodePoints = ConvertToScreenPoints(nodes, MainCanvasWidth, MainCanvasHeight, MinFuncY, MaxFuncY);
                ExactPoints = ConvertToScreenPoints(exact, MainCanvasWidth, MainCanvasHeight, MinFuncY, MaxFuncY);
                LinearPoints = ConvertToScreenPoints(interpolated[LinearIndex], MainCanvasWidth, MainCanvasHeight, MinFuncY, MaxFuncY);
                HermitePoints = ConvertToScreenPoints(interpolated[HermiteIndex], MainCanvasWidth, MainCanvasHeight, MinFuncY, MaxFuncY);

                LinearErrorPoints = ConvertToScreenPoints(linearErrors, ErrorCanvasWidth, ErrorCanvasHeight, 0.0, maxErrorY);
                HermiteErrorPoints = ConvertToScreenPoints(hermiteErrors, ErrorCanvasWidth, ErrorCanvasHeight, 0.0, maxErrorY);

                ErrorMessage = "";
                InfoMessage = "Вузлів A1: " + nodes.Length +
                              "\nТочок A2: " + count +
                              "\nМакс. похибка лінійної: " + maxLinearError.ToString("F4") +
                              "\nМакс. похибка Ерміта: " + maxHermiteError.ToString("F4");
            }
            catch (ArgumentException ex)
            {
                SetErrorState(ex.Message);
            }
        }

        private PointD[] CreateSupportPoints(double h1)
        {
            if (_isNonUniformMode)
            {
                PointD[] customNodes = new PointD[NonUniformX.Length];
                for (int i = 0; i < NonUniformX.Length; i++)
                {
                    customNodes[i] = new PointD(NonUniformX[i], TestFunction(NonUniformX[i]));
                }

                return customNodes;
            }

            List<PointD> list = new List<PointD>();
            int index = 0;
            double x = StartX;

            while (x < EndX - Interpolation.MinXDifference)
            {
                list.Add(new PointD(x, TestFunction(x)));
                index++;
                x = StartX + index * h1;
            }

            list.Add(new PointD(EndX, TestFunction(EndX)));
            return list.ToArray();
        }

        private double TestFunction(double x)
        {
            return Math.Sin(x);
        }

        private PointCollection ConvertToScreenPoints(
            IReadOnlyList<PointD> data,
            double width,
            double height,
            double minY,
            double maxY)
        {
            PointCollection result = new PointCollection();
            double plotWidth = width - 2.0 * CanvasMargin;
            double plotHeight = height - 2.0 * CanvasMargin;

            for (int i = 0; i < data.Count; i++)
            {
                double normX = (data[i].X - StartX) / (EndX - StartX);
                double normY = (data[i].Y - minY) / (maxY - minY);

                double screenX = CanvasMargin + normX * plotWidth;
                double screenY = height - CanvasMargin - normY * plotHeight;
                result.Add(new Point(screenX, screenY));
            }

            return result;
        }

        private void SetErrorState(string message)
        {
            ErrorMessage = message;
            InfoMessage = "";
            NodePoints = new PointCollection();
            ExactPoints = new PointCollection();
            LinearPoints = new PointCollection();
            HermitePoints = new PointCollection();
            LinearErrorPoints = new PointCollection();
            HermiteErrorPoints = new PointCollection();
        }

        private bool TryReadDouble(string text, out double value)
        {
            return double.TryParse(text.Replace(',', '.'), NumberStyles.Float,
                                   CultureInfo.InvariantCulture, out value);
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
