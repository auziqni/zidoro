using System.Windows;
using System.Windows.Controls;

namespace zidoro;

public partial class HalamanSatu : Page
{
 public HalamanSatu()
 {
  InitializeComponent();
 }

 private void KeDua_Click(object sender, RoutedEventArgs e)
 {
  NavigationService.Navigate(new HalamanDua());
 }
}