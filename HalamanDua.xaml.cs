using System.Windows;
using System.Windows.Controls;

namespace zidoro;

public partial class HalamanDua : Page
{
 public HalamanDua()
 {
  InitializeComponent();
 }

 private void KeDua_Click(object sender, RoutedEventArgs e)
 {
  NavigationService.Navigate(new HalamanSatu());
 }
}