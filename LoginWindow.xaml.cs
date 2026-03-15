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
using System.Windows.Shapes;

namespace GlobusApp
{
    /// <summary>
    /// Логика взаимодействия для LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        GlobusTdbContext _context = new GlobusTdbContext();
        private User currentUser;

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            var userdata = _context.Users.Include(c => c.Role).FirstOrDefault(u => u.Login == LoginBox.Text && u.Password == PasswordBox.Password);
            currentUser = userdata;
            if (currentUser == null)
            {
                MessageBox.Show("Пользователь не найден");
                return;
            }
            MainWindow window = new MainWindow(currentUser);
            window.Show();
            this.Close();
        }

        private void ButtonGuest_Click(object sender, RoutedEventArgs e)
        {
            User user = new User()
            {
                Role = new Role()
                {
                    Id = 0,
                    Name = null,
                }
            };
            currentUser = user;
            MainWindow window = new MainWindow(currentUser);
            window.Show();
            this.Close();
        }
    }
}
