using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using VelvetEyebrows.Model;
using VelvetEyebrows.Services;
using System.Globalization;

namespace VelvetEyebrows.Pages
{
    /// <summary>
    /// Логика взаимодействия для AddRequest.xaml
    /// </summary>
    public partial class AddRequest : Page
    {
        TimeSpan endTime;

        ClientService _request = new ClientService();

        public AddRequest()
        {
            InitializeComponent();

            cbClient.ItemsSource = beauty_salonEntities.GetContext().Client.ToList();
            cbService.ItemsSource = beauty_salonEntities.GetContext().Service.ToList();

            DataContext = _request;
            _request.Date = DateTime.Now;
        }

        private void CalculateEndTime()
        {
            if (_request.ServiceID != 0 && !string.IsNullOrEmpty(tbStartTime.Text))
            {
                var service = beauty_salonEntities.GetContext().Service.FirstOrDefault(s => s.ID == _request.ServiceID);
                if (service != null)
                {
                    endTime = _request.StartTime.Add(TimeSpan.FromSeconds(service.DurationInSeconds));
                    tblEndTime.Text = endTime.ToString(@"hh\:mm");
                }
            }
        }

        private bool ValidateTime(string timeString, out TimeSpan time, out string errorMessage)
        {
            time = TimeSpan.Zero;
            errorMessage = null;

            if (string.IsNullOrWhiteSpace(timeString))
            {
                errorMessage = "Время не может быть пустым";
                return false;
            }

            if (TimeSpan.TryParseExact(timeString, "hh\\:mm\\:ss",
                CultureInfo.InvariantCulture, out time))
            {
                return true;
            }

            if (TimeSpan.TryParseExact(timeString, "hh\\:mm",
                CultureInfo.InvariantCulture, out time))
            {
                return true;
            }

            errorMessage = "Неверный формат времени. Используйте ЧЧ:ММ:СС или ЧЧ:ММ (например, 09:30:00 или 09:30)";
            return false;
        }

        private bool ValidateForm()
        {
            StringBuilder errors = new StringBuilder();

            if (cbClient.SelectedItem == null)
                errors.AppendLine("Выберите клиента");

            if (cbService.SelectedItem == null)
                errors.AppendLine("Выберите услугу");

            if (dpDate.SelectedDate == null)
                errors.AppendLine("Выберите дату");
            else if (dpDate.SelectedDate < DateTime.Today)
                errors.AppendLine("Нельзя выбрать прошедшую дату");

            if (!ValidateTime(tbStartTime.Text, out TimeSpan startTime, out string timeError))
            {
                errors.AppendLine(timeError);
            }
            else
            {
                if (dpDate.SelectedDate?.Date == DateTime.Today && startTime < DateTime.Now.TimeOfDay)
                {
                    errors.AppendLine("Нельзя выбрать прошедшее время для сегодняшней даты");
                }

                var openingTime = new TimeSpan(8, 0, 0);
                var closingTime = new TimeSpan(20, 0, 0);
                if (startTime < openingTime || startTime > closingTime)
                {
                    errors.AppendLine("Время работы салона: с 08:00 до 20:00");
                }
            }

            if (errors.Length > 0)
            {
                MessageBox.Show(errors.ToString(), "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private void cbService_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            CalculateEndTime();
        }

        private void dpDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dpDate.SelectedDate != null)
            {
                _request.Date = dpDate.SelectedDate.Value;
                CalculateEndTime();
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm())
                return;

            var context = beauty_salonEntities.GetContext();

            try
            {
                context.ClientService.Add(_request);
                context.SaveChanges();
                MessageBox.Show("Данные сохранены!", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                string errorMessage = GetFullErrorMessage(ex);
                MessageBox.Show(errorMessage, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private string GetFullErrorMessage(Exception ex)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(ex.Message);

            Exception inner = ex.InnerException;
            int level = 1;

            while (inner != null)
            {
                sb.AppendLine($"\n--- Внутреннее исключение (уровень {level}): ---");
                sb.AppendLine(inner.Message);
                inner = inner.InnerException;
                level++;
            }

            return sb.ToString();
        }
    }
}