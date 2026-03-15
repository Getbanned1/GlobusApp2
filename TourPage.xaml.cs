using GlobusApp.Models;
using Microsoft.EntityFrameworkCore;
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

namespace GlobusApp
{
    /// <summary>
    /// Логика взаимодействия для TourPage.xaml
    /// </summary>
    public partial class TourPage : Page
    {
        GlobusTdbContext _context = new GlobusTdbContext();
        private User _currentUser;
        public TourPage(User user)
        {
            InitializeComponent();
            LoadData();
            _context = new();
            _currentUser = user;
            SearchMenu.Visibility = user.Role.Name == null ? Visibility.Collapsed : Visibility.Visible;
        }

        public void LoadData()
        {
            TourCard.ItemsSource = _context.Tours.Include(t => t.Applications).Include(t => t.Bus).Include(t => t.Country).ToList();
        }
        private void UpdateTours()
        {
            using (var context = new GlobusTdbContext())
            {

                var query = context.Tours
                    .Include(t => t.Country)      
                    .Include(t => t.Bus)          
                    .Include(t => t.Applications).AsQueryable();
                if (!string.IsNullOrWhiteSpace(SearchBar.Text))
                {
                    string searchText = SearchBar.Text.ToLower();
                    query = query.Where(t => t.Name.ToLower().Contains(searchText) || t.Id.ToString().Contains(searchText));
                }

                TourCard.ItemsSource = query.ToList();
            }
        }

        private void Tours_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateTours();
        }

        private void TourCard_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TourCard.SelectedItem is Tour || _currentUser.Role.Name != null)
            {
                Tour selectedtour = (Tour)TourCard.SelectedItem;
                var result = MessageBox.Show( "Вы хотите оставит заявку на тур" + $"Название: {selectedtour.Name}\n" +
                    $"Страна: {selectedtour.Country?.CountryName}\n" +
                    $"Автобус: {selectedtour.Bus?.Name}\n" +
                    $"Цена: {selectedtour.Price}\n" +
                    $"Свободных мест: {selectedtour.SeatsNotTaken} ?", "Заявка на тур" , MessageBoxButton.YesNo, MessageBoxImage.Information );
                if (result == MessageBoxResult.Yes)
                {
                    Models.Application application = new Models.Application
                    {
                        UserId = _currentUser.Id,
                        TourId = selectedtour.Id,
                        StatusId = 1,
                        Date = DateOnly.FromDateTime(DateTime.Now),
                        NumberOfPeople = 1,
                        TotalCost = selectedtour.Price,
                    };
                    if (application.NumberOfPeople > selectedtour.SeatsNotTaken)
                    {
                        MessageBox.Show($"Недостаточно свободных слотов для услуги \"{selectedtour.Name}\".");
                        return;
                    }
                    _context.Applications.Add(application);
                    _context.Tours.First(t => t.Id == selectedtour.Id).SeatsNotTaken -= application.NumberOfPeople;
                    _context.SaveChanges();
                    MessageBox.Show("Заявка успешно создана!");
                }
            }
            
        }
    }
}
