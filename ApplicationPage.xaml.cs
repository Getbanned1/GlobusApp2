using GlobusApp;
using GlobusApp.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using static System.Net.Mime.MediaTypeNames;

namespace GlobusTech
{
    /// <summary>
    /// Логика взаимодействия для ApplicationPage.xaml
    /// </summary>
    public partial class ApplicationPage : Page
    {
        private ObservableCollection<GlobusApp.Models.Application> _applicationPages;
        private GlobusTdbContext _context;
        public ApplicationPage(User currentUser)
        {
            InitializeComponent();
            _applicationPages = new();
            _context = new();
            var statuses = _context.ApplicationStatuses.Select(s => s.Status).ToList();
            statuses.Insert(0, "Все");
            StatusSortBox.ItemsSource = statuses;
            LoadApplications();
        }
        public void LoadApplications()
        {
            try
            {


                _applicationPages.Clear();
                var query = _context.Applications
                    .Include(a => a.Status)
                    .Include(a => a.User)
                    .Include(a => a.Tour)
                    .AsQueryable();



                if (StatusSortBox.SelectedItem != null && StatusSortBox.SelectedItem.ToString() != "Все")
                {
                    query = query.Where(q => q.Status.Status == StatusSortBox.SelectedItem.ToString());

                }

                if (!string.IsNullOrEmpty(SearchBox.Text))
                {
                    var searchText = SearchBox.Text.ToLower();
                    query = query.Where(q => q.Tour.Name.ToLower().Contains(searchText));
                }
                foreach (var item in query)
                    _applicationPages.Add(item);
                if (ApplicationGrid.ItemsSource == null)
                    ApplicationGrid.ItemsSource = _applicationPages;
                LoadComboboxData();
            }
            catch  (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.GetType().Name}");
            }
            


        }

        private void LoadComboboxData()
        {
            if (StatusColumn.ItemsSource == null)
            {
                StatusColumn.ItemsSource = _context.ApplicationStatuses.ToList();
                StatusColumn.DisplayMemberPath = "Status";
                StatusColumn.SelectedItemBinding = new Binding("Status");
            }
            if (FullNameColumn.ItemsSource == null)
            {
                FullNameColumn.ItemsSource = _context.Users.ToList();
                FullNameColumn.DisplayMemberPath = "FullName";
                FullNameColumn.SelectedItemBinding = new Binding("User");
            }
            if (ServiceColumn.ItemsSource == null)
            {
                ServiceColumn.ItemsSource = _context.Tours.ToList();
                ServiceColumn.DisplayMemberPath = "Name";
                ServiceColumn.SelectedItemBinding = new Binding("Tour");
            }


        }

        private void AddApplication_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var application = new GlobusApp.Models.Application
                {
                    // Id не нужно задавать вручную - БД сама сгенерирует
                    Tour = _context.Tours.FirstOrDefault(),
                    User = _context.Users.FirstOrDefault(),
                    Date = DateOnly.FromDateTime(DateTime.Now),
                    NumberOfPeople = 1,
                    Comment = null,
                    Status = _context.ApplicationStatuses.First(s => s.Status == "Новая")
                };

                if (application.Tour == null || application.User == null)
                {
                    MessageBox.Show("Не удалось создать заявку: отсутствуют необходимые данные");
                    return;
                }

                if (application.NumberOfPeople > application.Tour.SeatsNotTaken)
                {
                    MessageBox.Show($"Недостаточно свободных слотов для услуги \"{application.Tour.Name}\".");
                    return;
                }

                _context.Applications.Add(application);
                _context.SaveChanges(); // Сохраняем сразу, чтобы получить ID

                // Перезагружаем данные с новыми значениями
                LoadApplications();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении заявки: {ex.Message}");
            }
        }

        private async void DeleteApplication_ClickAsync(object sender, RoutedEventArgs e)
        {
            if (ApplicationGrid.SelectedItem is not GlobusApp.Models.Application selectedappl)
                return;

            var result = MessageBox.Show(
                $"Удалить заявку {selectedappl.Tour.Name}?",
                "Подтверждение",
                MessageBoxButton.YesNo);

            if (result != MessageBoxResult.Yes)
                return;

            _applicationPages.Remove(selectedappl);
            _context.Applications.Remove(selectedappl);
            await _context.SaveChangesAsync();
        }

        private async void SaveChanges_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ApplicationGrid.CommitEdit(DataGridEditingUnit.Row, true);
                UpdateCost();
                foreach (var Tour in _context.Tours)
                {
                    if (Tour.SeatsNotTaken < 0)
                        throw new InvalidOperationException($"Услуга {Tour.Name} имеет отрицательное количество лицензий!");
                }
                await _context.SaveChangesAsync();
                MessageBox.Show("Данные сохранены","Успешная операция",MessageBoxButton.OK , MessageBoxImage.Information);
                _applicationPages.Clear();
                LoadApplications();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message},Тип{ex.GetType().Name}");
            }
        }

        private void UpdateCost()
        {
            foreach (var app in _applicationPages)
            {
                app.TotalCost = (app.Tour?.Price ?? 0) * app.NumberOfPeople;
            }

        }

        private void StatusSortBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadApplications();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            Hintfio.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            LoadApplications();
        }
        private void ApplicationGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.Row.Item is not GlobusApp.Models.Application app)
                return;
            if (e.Column.Header == "Количество человек")
            {

                if (app.NumberOfPeople - app.Tour.SeatsNotTaken < 0)
                {
                    MessageBox.Show($"Недостаточно свободных слотов для услуги \"{app.Tour.Name}\".");
                } 
                
            }
            // Смотрим, изменилась ли колонка "Статус"
            if (e.Column.Header.ToString() == "Статус")
            {
                var newStatus = app.Status;
                var confirmedStatus = _context.ApplicationStatuses.FirstOrDefault(s => s.Status == "Подтверждена");

                if (newStatus == confirmedStatus)
                {
                    // проверка свободных слотов
                    if (app.Tour == null)
                    {
                        MessageBox.Show("Выберите услугу!");
                        e.Cancel = true;
                        return;
                    }

                    if (app.NumberOfPeople > app.Tour.SeatsNotTaken)
                    {
                        MessageBox.Show($"Недостаточно свободных слотов для услуги \"{app.Tour.Name}\".");
                        app.Status = _context.ApplicationStatuses.First(s => s.Status == "Отменена");
                        _context.SaveChanges();
                        LoadApplications();
                        e.Cancel = true;
                        return;
                    }
                    app.Tour.SeatsNotTaken -= app.NumberOfPeople;
                }
            }
        }

    }
}
