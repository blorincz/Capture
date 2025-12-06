using System.Windows;
using System.Windows.Controls;

namespace CaptureGame
{
    public partial class DifficultyDialog : Window
    {
        public int SelectedDifficulty { get; private set; } = 5;

        public DifficultyDialog()
        {
            InitializeComponent();
        }

        private void DifficultyButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string difficultyString)
            {
                if (int.TryParse(difficultyString, out int difficulty))
                {
                    SelectedDifficulty = difficulty;
                    DialogResult = true;
                    Close();
                }
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}