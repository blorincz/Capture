using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace CaptureGame
{
    public enum CellType
    {
        Empty,
        Player,
        Beast,
        ReverseBeast,
        Wall,
        Block
    }

    public enum BlockDisplayMode
    {
        Modern,     // Colored blocks (current style)
        PETSCII     // Authentic PETSCII character
    }

    public partial class MainWindow : Window
    {
        // Game constants
        private const int GRID_WIDTH = 40;
        private const int GRID_HEIGHT = 21;
        private const int INITIAL_BEASTS = 1;
        private const int INITIAL_BLOCKS = 200;

        // Game state
        private int difficulty = 5;
        private int playerScore = 0;
        private int beastScore = 0;
        private bool gameRunning = false;
        private DateTime gameStartTime;
        private BlockDisplayMode currentBlockDisplay = BlockDisplayMode.PETSCII;
        private bool isAnimating = false;

        // Game grid
        private readonly CellType[,] gameGrid = new CellType[GRID_HEIGHT, GRID_WIDTH];
        private readonly Border[,] gridCells = new Border[GRID_HEIGHT, GRID_WIDTH];

        // Player position
        private (int Row, int Col) playerPosition;

        // Beasts
        private class Beast
        {
            public int Row { get; set; }
            public int Col { get; set; }
            public int MoveCounter { get; set; }
            public bool Active { get; set; } = true;
            public bool IsTrapped { get; set; } = false;
        }

        private readonly List<Beast> beasts = [];
        private readonly Random random = new();

        // Timer
        private DispatcherTimer gameTimer;

        // Direction mappings (numpad style)
        private Dictionary<Key, (int dr, int dc)> directionMap = new Dictionary<Key, (int, int)>
        {
            // Numpad
            { Key.NumPad7, (-1, -1) }, { Key.NumPad8, (-1, 0) }, { Key.NumPad9, (-1, 1) },
            { Key.NumPad4, (0, -1) },  { Key.NumPad5, (0, 0) },  { Key.NumPad6, (0, 1) },
            { Key.NumPad1, (1, -1) },  { Key.NumPad2, (1, 0) },  { Key.NumPad3, (1, 1) },
            
            // Alternative keys
            { Key.Q, (-1, -1) }, { Key.W, (-1, 0) }, { Key.E, (-1, 1) },
            { Key.A, (0, -1) },  { Key.S, (0, 0) },  { Key.D, (0, 1) },
            { Key.Z, (1, -1) },  { Key.X, (1, 0) },  { Key.C, (1, 1) }
        };

        private readonly DisplayModeViewModel displayModeVM = new();

        public MainWindow()
        {
            displayModeVM.PropertyChanged += DisplayModeVM_PropertyChanged;
            InitializeComponent();
            this.DataContext = displayModeVM;
            InitializeGame();
            ShowStartScreen();
        }

        private void DisplayModeVM_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DisplayModeViewModel.CurrentMode))
            {
                currentBlockDisplay = displayModeVM.CurrentMode;
                RedrawGrid();
            }
        }

        private void InitializeGame()
        {
            // Create game timer
            gameTimer = new DispatcherTimer();
            gameTimer.Interval = TimeSpan.FromMilliseconds(150);
            gameTimer.Tick += GameTimer_Tick;

            // Initialize grid cells
            InitializeGridCells();
            InitializeDisplayMode();
        }

        private void InitializeDisplayMode()
        {
            // Check if Pet Me font is available
            if (!PetsciiCharacterMap.IsPetMeFontAvailable())
            {
                // Fall back to modern mode if Pet Me not available
                currentBlockDisplay = BlockDisplayMode.Modern;

                // Update menu items
                if (PetsciiModeItem != null) PetsciiModeItem.IsEnabled = false;
                if (ModernModeItem != null) ModernModeItem.IsChecked = true;

                MessageBox.Show("Pet Me font not found. Using Modern mode.",
                               "Font Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void InitializeGridCells()
        {
            GameGrid.Items.Clear();

            for (int row = 0; row < GRID_HEIGHT; row++)
            {
                for (int col = 0; col < GRID_WIDTH; col++)
                {
                    var cell = CreateCell(CellType.Empty);
                    gridCells[row, col] = cell;
                    GameGrid.Items.Add(cell);
                }
            }
        }

        private void RedrawGrid()
        {
            if (gridCells == null || GameGrid == null) return;

            for (int row = 0; row < GRID_HEIGHT; row++)
            {
                for (int col = 0; col < GRID_WIDTH; col++)
                {
                    // Recreate each cell with current display mode
                    UpdateCell(row, col, gameGrid[row, col]);
                }
            }
        }

        private Border CreateCell(CellType type)
        {
            Border border = new Border();

            if (currentBlockDisplay == BlockDisplayMode.Modern)
            {
                // MODERN MODE: Use XAML-defined styles
                string styleKey = type switch
                {
                    CellType.Player => "ModernPlayerCell",
                    CellType.Beast => "ModernBeastCell",
                    CellType.Wall => "ModernWallCell",
                    CellType.Block => "ModernBlockCell",
                    _ => "GameCell"  // Empty cells use base style
                };

                border.Style = (Style)FindResource(styleKey);

                // Empty cells need black background
                if (type == CellType.Empty)
                {
                    border.Background = Brushes.Black;
                }
            }
            else // PETSCII MODE
            {
                // PETSCII MODE: Use text-based display
                border.Style = (Style)FindResource("PetsciiCell");

                // Create text block with PETSCII character
                var textBlock = new TextBlock
                {
                    Style = (Style)FindResource("PetsciiText"),
                    Text = PetsciiCharacterMap.GetCharacter(type, true)
                };

                // Set color based on cell type
                string colorResource = type switch
                {
                    CellType.Player => "RetroGreen",
                    CellType.Beast => "RetroGreen",
                    CellType.ReverseBeast => "RetroGreen",
                    CellType.Wall => "MediumGreen",
                    CellType.Block => "RetroGreen",
                    _ => "RetroGreen"
                };

                textBlock.Foreground = (Brush)FindResource(colorResource);
                border.Child = textBlock;
            }

            // Set tooltip
            string tooltip = type switch
            {
                CellType.Player => "Player",
                CellType.Beast => "Wild Beast",
                CellType.Wall => "Wall",
                CellType.Block => "Movable Block",
                _ => "Empty Space"
            };

            if (currentBlockDisplay == BlockDisplayMode.PETSCII)
            {
                tooltip += " (PETSCII)";
            }

            ToolTipService.SetToolTip(border, tooltip);

            return border;
        }

        private void UpdateCell(int row, int col, CellType type)
        {
            if (gridCells[row, col] == null) return;

            var newCell = CreateCell(type);
            _ = gridCells[row, col];

            // Replace in grid
            int index = row * GRID_WIDTH + col;
            GameGrid.Items[index] = newCell;
            gridCells[row, col] = newCell;

            // Update game grid
            gameGrid[row, col] = type;
        }

        private void DiscoverPetMeCharacters()
        {
            // This method helps you find the correct character codes in Pet Me font
            var dialog = new Window
            {
                Title = "Pet Me Font Character Explorer",
                Width = 600,
                Height = 400,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this
            };

            var stackPanel = new StackPanel();

            // Instructions
            stackPanel.Children.Add(new TextBlock
            {
                Text = "Look for PETSCII characters in Pet Me font:",
                Margin = new Thickness(10),
                FontWeight = FontWeights.Bold
            });

            // Test common PETSCII code ranges
            for (int rangeStart = 0xE000; rangeStart <= 0xE0FF; rangeStart += 16)
            {
                var wrapPanel = new WrapPanel();

                for (int i = 0; i < 16; i++)
                {
                    int codePoint = rangeStart + i;
                    var charText = new TextBlock
                    {
                        Text = $"0x{codePoint:X4}: {(char)codePoint}",
                        FontFamily = new FontFamily("Pet Me, Segoe UI Symbol"),
                        FontSize = 12,
                        Margin = new Thickness(5),
                        ToolTip = $"U+{codePoint:X4}"
                    };
                    wrapPanel.Children.Add(charText);
                }

                stackPanel.Children.Add(wrapPanel);
            }

            dialog.Content = new ScrollViewer { Content = stackPanel };
            dialog.ShowDialog();
        }

        private void ShowStartScreen()
        {
            StartScreen.Visibility = Visibility.Visible;
            GameScreen.Visibility = Visibility.Collapsed;
            GameOverScreen.Visibility = Visibility.Collapsed;
            Focus();
        }

        private void ShowGameScreen()
        {
            StartScreen.Visibility = Visibility.Collapsed;
            GameScreen.Visibility = Visibility.Visible;
            GameOverScreen.Visibility = Visibility.Collapsed;
            Focus();
        }

        private void ShowGameOverScreen(string resultText)
        {
            GameResultText.Text = resultText;
            GameOverScreen.Visibility = Visibility.Visible;
            Focus();
        }

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            ShowDifficultyDialog();
        }

        private void ShowDifficultyDialog()
        {
            var dialog = new DifficultyDialog();
            if (dialog.ShowDialog() == true)
            {
                // Original: difficulty = 9 - selectedValue
                // So 1=hard (df=8), 9=easy (df=0)
                difficulty = 9 - dialog.SelectedDifficulty;
                StartNewGame();
            }
        }

        private void StartNewGame()
        {
            // Reset game state
            gameRunning = true;
            isAnimating = false;
            beasts.Clear();

            // Clear grid
            ClearGrid();
            InitializeGameBoard();

            // Place 200 blocks first (original: n=200)
            for (int i = 0; i < INITIAL_BLOCKS; i++)
            {
                PlaceBlock();
            }

            // Place player
            PlacePlayer();

            // Place 1 beast (original: b=1)
            for (int i = 0; i < INITIAL_BEASTS; i++)
            {
                PlaceBeast();
            }

            // Update display
            UpdateScoreDisplay();

            // Start game
            gameStartTime = DateTime.Now;
            gameTimer.Start();

            // Show game screen
            ShowGameScreen();
        }

        private void ClearGrid()
        {
            for (int row = 0; row < GRID_HEIGHT; row++)
            {
                for (int col = 0; col < GRID_WIDTH; col++)
                {
                    UpdateCell(row, col, CellType.Empty);
                }
            }
        }

        private void InitializeGameBoard()
        {
            // Create border walls
            for (int row = 0; row < GRID_HEIGHT; row++)
            {
                for (int col = 0; col < GRID_WIDTH; col++)
                {
                    if (row == 0 || row == GRID_HEIGHT - 1 ||
                        col == 0 || col == GRID_WIDTH - 1)
                    {
                        UpdateCell(row, col, CellType.Wall);
                    }
                }
            }
        }

        private void PlacePlayer()
        {
            // Find random empty position
            int row, col;
            do
            {
                row = random.Next(1, GRID_HEIGHT - 1);
                col = random.Next(1, GRID_WIDTH - 1);
            } while (gameGrid[row, col] != CellType.Empty);

            playerPosition = (row, col);
            UpdateCell(row, col, CellType.Player);
        }

        private void PlaceBeast()
        {
            Beast beast = new Beast
            {
                MoveCounter = random.Next(difficulty)  // Original line 370
            };

            // Find position not adjacent to player
            int attempts = 0;
            do
            {
                beast.Row = random.Next(1, GRID_HEIGHT - 1);
                beast.Col = random.Next(1, GRID_WIDTH - 1);
                attempts++;

                if (attempts > 1000)
                {
                    // Emergency placement
                    for (int row = 1; row < GRID_HEIGHT - 1; row++)
                    {
                        for (int col = 1; col < GRID_WIDTH - 1; col++)
                        {
                            if (gameGrid[row, col] == CellType.Empty)
                            {
                                beast.Row = row;
                                beast.Col = col;
                                goto BeastPlaced;
                            }
                        }
                    }
                }
            } while (gameGrid[beast.Row, beast.Col] != CellType.Empty ||
                    IsAdjacentToPlayer(beast.Row, beast.Col));

        BeastPlaced:
            beasts.Add(beast);
            UpdateCell(beast.Row, beast.Col, CellType.Beast);
        }

        private void PlaceBlock()
        {
            int row, col;
            do
            {
                row = random.Next(1, GRID_HEIGHT - 1);
                col = random.Next(1, GRID_WIDTH - 1);
            } while (gameGrid[row, col] != CellType.Empty);

            UpdateCell(row, col, CellType.Block);
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (!gameRunning || !directionMap.ContainsKey(e.Key))
                return;

            var (dr, dc) = directionMap[e.Key];
            if (dr == 0 && dc == 0) return; // No movement key

            TryMovePlayer(dr, dc);
        }

        private void TryMovePlayer(int dr, int dc)
        {
            int newRow = playerPosition.Row + dr;
            int newCol = playerPosition.Col + dc;

            // Check bounds
            if (newRow < 0 || newRow >= GRID_HEIGHT ||
                newCol < 0 || newCol >= GRID_WIDTH)
                return;

            CellType targetCell = gameGrid[newRow, newCol];

            // Check what's in the target cell
            switch (targetCell)
            {
                case CellType.Empty:
                    // Simple move
                    MovePlayerTo(newRow, newCol);
                    break;

                case CellType.Block:
                    // Try to push the block
                    if (TryPushBlock(newRow, newCol, dr, dc))
                    {
                        MovePlayerTo(newRow, newCol);
                    }
                    break;

                case CellType.Beast:
                    // Player gets eaten!
                    PlayerEaten();
                    break;

                case CellType.Wall:
                    // Can't move through walls
                    break;
            }
        }

        private void MovePlayerTo(int row, int col)
        {
            UpdateCell(playerPosition.Row, playerPosition.Col, CellType.Empty);
            playerPosition = (row, col);
            UpdateCell(row, col, CellType.Player);
        }

        private bool TryPushBlock(int blockRow, int blockCol, int dr, int dc)
        {
            int newBlockRow = blockRow + dr;
            int newBlockCol = blockCol + dc;

            // Check if block can be pushed
            if (newBlockRow < 0 || newBlockRow >= GRID_HEIGHT ||
                newBlockCol < 0 || newBlockCol >= GRID_WIDTH)
                return false;

            CellType cellBeyond = gameGrid[newBlockRow, newBlockCol];

            // Block can be pushed into empty space or onto another block (chain push)
            if (cellBeyond == CellType.Empty)
            {
                // Move the block
                UpdateCell(newBlockRow, newBlockCol, CellType.Block);
                return true;
            }
            else if (cellBeyond == CellType.Block)
            {
                // Try to push both blocks
                if (TryPushBlock(newBlockRow, newBlockCol, dr, dc))
                {
                    UpdateCell(newBlockRow, newBlockCol, CellType.Block);
                    return true;
                }
            }
            else if (cellBeyond == CellType.Beast)
            {
                // Pushing a block onto a beast traps it!
                UpdateCell(newBlockRow, newBlockCol, CellType.Block);
                return true;
            }

            return false;
        }

        private void MoveBeasts()
        {
            int k = 0; // Active beast counter

            foreach (var beast in beasts.Where(b => b.Active && !b.IsTrapped))
            {
                beast.MoveCounter--;

                if (beast.MoveCounter >= 0)
                {
                    k++;
                    continue;
                }

                beast.MoveCounter = random.Next(difficulty);

                // Check if beast is adjacent to player
                bool isAdjacent = Math.Abs(beast.Row - playerPosition.Row) <= 1 &&
                                  Math.Abs(beast.Col - playerPosition.Col) <= 1;

                if (isAdjacent)
                {
                    // Try to move into player's cell
                    int dr = Math.Sign(playerPosition.Row - beast.Row);
                    int dc = Math.Sign(playerPosition.Col - beast.Col);

                    int targetRow = beast.Row + dr;
                    int targetCol = beast.Col + dc;

                    // Is this move onto the player?
                    if (targetRow == playerPosition.Row && targetCol == playerPosition.Col)
                    {
                        // Move beast onto player
                        UpdateCell(beast.Row, beast.Col, CellType.Empty);
                        beast.Row = targetRow;
                        beast.Col = targetCol;
                        UpdateCell(targetRow, targetCol, CellType.Beast);

                        // Player is eaten!
                        PlayerEaten();
                        return;
                    }
                    else
                    {
                        // Try to move (might be blocked)
                        TryMoveBeast(beast);
                    }
                }
                else
                {
                    // Not adjacent - try normal movement
                    TryMoveBeast(beast);
                }

                k++;

                // Check if beast somehow ended up on player
                if (beast.Row == playerPosition.Row && beast.Col == playerPosition.Col)
                {
                    PlayerEaten();
                    return;
                }
            }

            // Update trapped status for all active beasts
            foreach (var beast in beasts.Where(b => b.Active))
            {
                beast.IsTrapped = !HasEscapeRoute(beast.Row, beast.Col);
            }

            // Win condition: All active beasts are trapped
            if (gameRunning && beasts.Any(b => b.Active) && beasts.All(b => !b.Active || b.IsTrapped))
            {
                RoundWon();
            }
        }

        private bool HasEscapeRoute(int row, int col)
        {
            // Check all 8 directions for any possible move
            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dr == 0 && dc == 0) continue;

                    int checkRow = row + dr;
                    int checkCol = col + dc;

                    if (CanBeastMoveTo(checkRow, checkCol))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void TryMoveBeast(Beast beast)
        {
            // Try to move toward player
            bool moved = false;

            // Get direction toward player
            int dr = Math.Sign(playerPosition.Row - beast.Row);
            int dc = Math.Sign(playerPosition.Col - beast.Col);

            // 1. Try diagonal
            if (dr != 0 && dc != 0 && CanBeastMoveTo(beast.Row + dr, beast.Col + dc))
            {
                moved = MoveBeastTo(beast, beast.Row + dr, beast.Col + dc);
            }

            // 2. Try horizontal
            if (!moved && dc != 0 && CanBeastMoveTo(beast.Row, beast.Col + dc))
            {
                moved = MoveBeastTo(beast, beast.Row, beast.Col + dc);
            }

            // 3. Try vertical
            if (!moved && dr != 0 && CanBeastMoveTo(beast.Row + dr, beast.Col))
            {
                moved = MoveBeastTo(beast, beast.Row + dr, beast.Col);
            }

            // 4. Try random move
            if (!moved)
            {
                List<(int dr, int dc)> directions = new List<(int, int)>
        {
            (-1, -1), (-1, 0), (-1, 1),
            (0, -1),           (0, 1),
            (1, -1),  (1, 0),  (1, 1)
        };

                var shuffled = directions.OrderBy(x => random.Next()).ToList();

                foreach (var (tryDr, tryDc) in shuffled)
                {
                    if (CanBeastMoveTo(beast.Row + tryDr, beast.Col + tryDc))
                    {
                        MoveBeastTo(beast, beast.Row + tryDr, beast.Col + tryDc);
                        break;
                    }
                }
            }
        }

        private bool MoveBeastTo(Beast beast, int newRow, int newCol)
        {
            UpdateCell(beast.Row, beast.Col, CellType.Empty);
            beast.Row = newRow;
            beast.Col = newCol;

            // Check if moving onto player
            if (newRow == playerPosition.Row && newCol == playerPosition.Col)
            {
                UpdateCell(newRow, newCol, CellType.Beast);
                PlayerEaten();
                return true;
            }
            else
            {
                UpdateCell(newRow, newCol, CellType.Beast);
                return true;
            }
        }

        private bool CanBeastMoveTo(int row, int col)
        {
            if (row < 0 || row >= GRID_HEIGHT || col < 0 || col >= GRID_WIDTH)
                return false;

            CellType cell = gameGrid[row, col];
            return cell == CellType.Empty || cell == CellType.Player;
        }

        private bool IsAdjacentToPlayer(int row, int col)
        {
            // Check if position is within 1 cell of player in any direction
            return Math.Abs(row - playerPosition.Row) <= 1 &&
                   Math.Abs(col - playerPosition.Col) <= 1;
        }

        private void PlayerEaten()
        {
            if (!gameRunning) return; // Already handled

            // Stop game immediately
            gameRunning = false;
            if (gameTimer != null && gameTimer.IsEnabled)
            {
                gameTimer.Stop();
            }

            // Increment score
            beastScore++;

            // Update display immediately
            UpdateScoreDisplay();

            // IMPORTANT: Clear any pending win conditions
            // by marking all beasts as "not trapped" since they ate the player
            foreach (var beast in beasts)
            {
                beast.IsTrapped = false;
                beast.Active = false; // Beast "deactivates" after eating player
            }

            // Visual feedback
            AnimatePlayerDeath();

            // Show result after animation completes
            // Note: We'll handle this in the animation completion
        }

        private void RoundWon()
        {
            if (!gameRunning) return; // Already handled

            // Stop game immediately
            gameRunning = false;
            if (gameTimer != null && gameTimer.IsEnabled)
            {
                gameTimer.Stop();
            }

            // Increment score
            playerScore++;

            // Update display immediately
            UpdateScoreDisplay();

            // Mark all beasts as properly trapped for animation
            foreach (var beast in beasts)
            {
                beast.IsTrapped = true;
            }

            // Visual feedback
            AnimateVictory();
        }

        private async void AnimatePlayerDeath()
        {
            if (isAnimating) return;
            isAnimating = true;

            try
            {
                int deathRow = playerPosition.Row;
                int deathCol = playerPosition.Col;

                for (int i = 0; i < 12; i++)  // 6 cycles
                {
                    bool isReverse = i % 2 == 0;

                    if (currentBlockDisplay == BlockDisplayMode.PETSCII)
                    {
                        // Get the cell at the death position
                        int index = deathRow * GRID_WIDTH + deathCol;
                        var currentCell = GameGrid.Items[index] as Border;

                        if (currentCell?.Child is TextBlock textBlock)
                        {
                            // Toggle foreground/background for reverse effect
                            if (isReverse)
                            {
                                // Reverse video: black text on colored background
                                textBlock.Foreground = Brushes.Black;
                                textBlock.Background = Brushes.Green;  // Green background
                                currentCell.Background = Brushes.Green;
                            }
                            else
                            {
                                // Normal: colored text on black background
                                textBlock.Foreground = Brushes.Green;
                                textBlock.Background = Brushes.Black;
                                currentCell.Background = Brushes.Black;
                            }

                            // Ensure beast character is shown
                            textBlock.Text = PetsciiCharacterMap.GetCharacter(CellType.Beast, true);
                        }
                    }
                    else
                    {
                        // Modern mode: toggle between red and black-red
                        UpdateCell(deathRow, deathCol, CellType.Beast);

                        // Get the cell to modify its appearance
                        int index = deathRow * GRID_WIDTH + deathCol;
                        if (GameGrid.Items[index] is Border border)
                        {
                            if (isReverse)
                            {
                                // Darker red for "reverse" effect
                                border.Background = Brushes.DarkRed;
                                border.BorderBrush = Brushes.Red;
                            }
                            else
                            {
                                // Normal red
                                border.Background = Brushes.Red;
                                border.BorderBrush = Brushes.DarkRed;
                            }
                        }
                    }

                    await System.Threading.Tasks.Task.Delay(150);
                }

                // Restore normal appearance
                UpdateCell(deathRow, deathCol, CellType.Beast);

                Dispatcher.Invoke(() =>
                {
                    ShowGameOverScreen("YOU HAVE BEEN EATEN BY A WILD BEAST!!!");
                });
            }
            finally
            {
                isAnimating = false;
            }
        }

        private async void AnimateVictory()
        {
            if (isAnimating) return;
            isAnimating = true;

            try
            {
                var activeBeasts = beasts.Where(b => b.Active || b.IsTrapped).ToList();
                for (int i = 0; i < 6; i++)
                {
                    foreach (var beast in activeBeasts)
                    {
                        UpdateCell(beast.Row, beast.Col,
                                  i % 2 == 0 ? CellType.Block : CellType.Beast);
                    }
                    await System.Threading.Tasks.Task.Delay(200);
                }

                // After animation, show game over screen
                Dispatcher.Invoke(() =>
                {
                    ShowGameOverScreen("VICTORY! YOU TRAPPED THE WILD BEASTS!");
                });
            }
            finally
            {
                isAnimating = false;
            }
        }

        private void UpdateScoreDisplay()
        {
            if (ScoreDisplay != null)
            {
                ScoreDisplay.Text = $"BEASTS: {beastScore}  YOU: {playerScore}";
            }

            if (gameRunning && TimeDisplay != null)
            {
                TimeSpan elapsed = DateTime.Now - gameStartTime;
                TimeDisplay.Text = $"TIME: {elapsed:mm\\:ss}";
            }
        }

        private bool ValidateGameState()
        {
            // Ensure player exists
            if (gameGrid[playerPosition.Row, playerPosition.Col] != CellType.Player)
            {
                Debug.WriteLine("ERROR: Player not found at expected position!");
                return false;
            }

            // Ensure at least one beast exists
            if (!beasts.Any(b => b.Active))
            {
                Debug.WriteLine("ERROR: No active beasts!");
                return false;
            }

            return true;
        }

        private void GameTimer_Tick(object sender, EventArgs e)
        {
            if (!gameRunning)
            {
                // Safety: stop timer if game isn't running
                gameTimer.Stop();
                return;
            }

            // Double-check player is still alive
            if (gameGrid[playerPosition.Row, playerPosition.Col] != CellType.Player)
            {
                PlayerEaten();
                return;
            }

            MoveBeasts();
            UpdateScoreDisplay();
        }

        private void PlayAgainButton_Click(object sender, RoutedEventArgs e)
        {
            StartNewGame();
        }

        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            ShowStartScreen();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        protected override void OnClosed(EventArgs e)
        {
            gameTimer?.Stop();
            base.OnClosed(e);
        }

        // ===== HELP MENU =====
        private void ShowControls_Click(object sender, RoutedEventArgs e)
        {
            var controlsDialog = new ControlsDialog();
            controlsDialog.Owner = this;
            controlsDialog.ShowDialog();
        }

        private void ShowAbout_Click(object sender, RoutedEventArgs e)
        {
            var aboutDialog = new AboutDialog();
            aboutDialog.Owner = this;
            aboutDialog.ShowDialog();
        }

        private void PauseGame_Click(object sender, RoutedEventArgs e)
        {
            if (gameRunning)
            {
                gameTimer.Stop();
                MessageBox.Show("Game Paused\nPress OK to resume", "Game Paused",
                               MessageBoxButton.OK, MessageBoxImage.Information);
                gameTimer.Start();
            }
        }

        private void ShowStats_Click(object sender, RoutedEventArgs e)
        {
            int totalGames = playerScore + beastScore;
            int winRate = totalGames > 0 ? (playerScore * 100) / totalGames : 0;

            string stats = $"Total Games: {totalGames}\n" +
                           $"Wins: {playerScore}\n" +
                           $"Losses: {beastScore}\n" +
                           $"Win Rate: {winRate}%";

            MessageBox.Show(stats, "Game Statistics",
                           MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ResetStats_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Reset all statistics to zero?", "Reset Statistics",
                                        MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                playerScore = 0;
                beastScore = 0;
                UpdateScoreDisplay();
            }
        }
    }
}