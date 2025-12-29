using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using System.Windows.Input;
using ReactiveUI;

namespace App.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        private string _statusMessage = "Готов к работе";
        private string _selectedElementType;
        private string _selectedSolverMethod;

        private double _residual = 0.0;
        private int _iterationCount = 0;
        private TimeSpan _calculationTime = TimeSpan.Zero;
        private string _calculationStatus = "Расчет не запущен";

        // Свойства для результатов
        public double Residual
        {
            get => _residual;
            set => this.RaiseAndSetIfChanged(ref _residual, value);
        }

        public int IterationCount
        {
            get => _iterationCount;
            set => this.RaiseAndSetIfChanged(ref _iterationCount, value);
        }

        public TimeSpan CalculationTime
        {
            get => _calculationTime;
            set => this.RaiseAndSetIfChanged(ref _calculationTime, value);
        }

        public string CalculationStatus
        {
            get => _calculationStatus;
            set => this.RaiseAndSetIfChanged(ref _calculationStatus, value);
        }

        // Свойства с использованием ReactiveUI
        public string StatusMessage
        {
            get => _statusMessage;
            set => this.RaiseAndSetIfChanged(ref _statusMessage, value);
        }

        public ObservableCollection<string> ElementTypes { get; }

        public string SelectedElementType
        {
            get => _selectedElementType;
            set => this.RaiseAndSetIfChanged(ref _selectedElementType, value);
        }

        public ObservableCollection<string> SolverMethods { get; }

        public string SelectedSolverMethod
        {
            get => _selectedSolverMethod;
            set => this.RaiseAndSetIfChanged(ref _selectedSolverMethod, value);
        }

        // Команды
        public ReactiveCommand<Unit, Unit> NewProjectCommand { get; }
        public ReactiveCommand<Unit, Unit> LoadProjectCommand { get; }
        public ReactiveCommand<Unit, Unit> SaveProjectCommand { get; }
        public ReactiveCommand<Unit, Unit> ExitCommand { get; }
        public ReactiveCommand<Unit, Unit> CalculateCommand { get; }
        public ReactiveCommand<Unit, Unit> AboutCommand { get; }
        public ReactiveCommand<Unit, Unit> ResetResultsCommand { get; }

        // Класс граничного условия
        public class BoundaryCondition : ReactiveObject
        {
            private int _conditionType = 1;
            private string _value;
            private string _value2;

            // Список доступных типов условий
            private static readonly string[] _availableConditionTypes = new[]
            {
                "Тип 1 (Дирихле)",
                "Тип 2 (Нейман)",
                "Тип 3 (Смешанное)"
            };

            public BoundaryCondition()
            {
                // Значение по умолчанию
                Value = "0.0";
            }

            public int ConditionType
            {
                get => _conditionType;
                set
                {
                    var oldValue = _conditionType;
                    if (this.RaiseAndSetIfChanged(ref _conditionType, value) != oldValue)
                    {
                        this.RaisePropertyChanged(nameof(IsValue2Visible));
                    }
                }
            }

            // Свойство для привязки к выпадающему списку
            public string ConditionTypeString
            {
                get
                {
                    if (_conditionType >= 1 && _conditionType <= 3)
                        return _availableConditionTypes[_conditionType - 1];
                    return _availableConditionTypes[0];
                }
                set
                {
                    // Находим индекс
                    var index = Array.IndexOf(_availableConditionTypes, value) + 1;
                    if (index >= 1 && index <= 3)
                    {
                        ConditionType = index;
                    }
                }
            }

            // Свойство для привязки к ItemsSource ComboBox
            public string[] AvailableConditionTypes => _availableConditionTypes;

            public string Value
            {
                get => _value;
                set => this.RaiseAndSetIfChanged(ref _value, value);
            }

            public string Value2
            {
                get => _value2;
                set => this.RaiseAndSetIfChanged(ref _value2, value);
            }

            // Свойства видимости полей
            public bool IsValueVisible => true; // Поле Value всегда видно

            public bool IsValue2Visible => _conditionType == 3; // Только для типа 3
        }

        private BoundaryCondition _selectedCondition;

        // Коллекция граничных условий
        public ObservableCollection<BoundaryCondition> Conditions { get; }

        // Выбранное условие
        public BoundaryCondition SelectedCondition
        {
            get => _selectedCondition;
            set => this.RaiseAndSetIfChanged(ref _selectedCondition, value);
        }

        // Команды для управления условиями
        public ReactiveCommand<Unit, Unit> AddConditionCommand { get; }
        public ReactiveCommand<BoundaryCondition, Unit> RemoveConditionCommand { get; }

        // Свойство для отображения количества условий
        private readonly ObservableAsPropertyHelper<int> _conditionsCount;
        public int ConditionsCount => _conditionsCount.Value;

        // Свойство для отображения/скрытия графика
        private bool _hasResults = false;
        public bool HasResults
        {
            get => _hasResults;
            set => this.RaiseAndSetIfChanged(ref _hasResults, value);
        }

        // Уровень масштаба
        private double _zoomLevel = 100;
        public double ZoomLevel
        {
            get => _zoomLevel;
            set
            {
                var clampedValue = Math.Clamp(value, 10, 1000);
                this.RaiseAndSetIfChanged(ref _zoomLevel, clampedValue);
            }
        }

        // Команды для управления масштабом
        public ICommand ZoomInCommand { get; }
        public ICommand ZoomOutCommand { get; }
        public ICommand ResetViewCommand { get; }
        public ICommand ToggleFullScreenCommand { get; }

        public MainWindowViewModel()
        {
            // Инициализация коллекций
            ElementTypes = new ObservableCollection<string> { "Гуренкова" };
            SelectedElementType = ElementTypes.FirstOrDefault();

            SolverMethods = new ObservableCollection<string> { "МГС", "ЛОС", "Pardiso" };
            SelectedSolverMethod = SolverMethods.FirstOrDefault();

            Conditions = new ObservableCollection<BoundaryCondition>();

            // Создание команд для меню
            NewProjectCommand = ReactiveCommand.Create(() => { StatusMessage = "Создан новый проект"; });

            LoadProjectCommand = ReactiveCommand.Create(() => { StatusMessage = "Загрузка проекта..."; });

            SaveProjectCommand = ReactiveCommand.Create(() => { StatusMessage = "Сохранение проекта..."; });

            ExitCommand = ReactiveCommand.Create(() => Environment.Exit(0));

            CalculateCommand = ReactiveCommand.Create(() =>
            {
                StatusMessage = "Выполняется расчет...";
                // Имитация расчета
                System.Threading.Thread.Sleep(1000);
                Residual = 0.0015;
                IterationCount = 125;
                CalculationTime = TimeSpan.FromSeconds(3.45);
                CalculationStatus = "Расчет завершен успешно";
                HasResults = true;
                StatusMessage = "Расчет завершен";
            });

            AboutCommand = ReactiveCommand.Create(() => { StatusMessage = "О программе"; });

            ResetResultsCommand = ReactiveCommand.Create(ResetResults);

            // Команды для управления граничными условиями
            AddConditionCommand = ReactiveCommand.Create(AddCondition);
            RemoveConditionCommand = ReactiveCommand.Create<BoundaryCondition>(RemoveCondition);

            // Вычисляемое свойство для количества условий
            _conditionsCount = this.WhenAnyValue(x => x.Conditions.Count)
                .ToProperty(this, x => x.ConditionsCount);

            // Инициализация команд масштабирования
            ZoomInCommand = ReactiveCommand.Create(() =>
            {
                ZoomLevel *= 1.2; // Увеличиваем масштаб на 20%
            });

            ZoomOutCommand = ReactiveCommand.Create(() =>
            {
                ZoomLevel *= 0.8; // Уменьшаем масштаб на 20%
            });

            ResetViewCommand = ReactiveCommand.Create(() =>
            {
                ZoomLevel = 100;
            });
        }

        // Метод добавления нового условия
        private void AddCondition()
        {
            var newCondition = new BoundaryCondition
            {
                ConditionType = 1, // По умолчанию Тип 1
                Value = "0.0",
                Value2 = string.Empty
            };

            Conditions.Add(newCondition);
            SelectedCondition = newCondition;
        }

        // Метод удаления условия
        private void RemoveCondition(BoundaryCondition condition)
        {
            if (condition != null && Conditions.Contains(condition))
            {
                Conditions.Remove(condition);
            }
        }

        private void ResetResults()
        {
            StatusMessage = "Результаты сброшены";
            CalculationStatus = "Расчет не запущен";

            // Сбрасываем все результаты
            Residual = 0.0;
            IterationCount = 0;
            CalculationTime = TimeSpan.Zero;
            HasResults = false;
        }
    }
}
