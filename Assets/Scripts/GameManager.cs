using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Script trung tâm điều khiển luồng của trò chơi (Singleton-like).
/// Quản lý điểm số, máu (trên UI), trạng thái Game Over,
/// và giao tiếp với các Spawner.
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("References")]
    // Tham chiếu đến các script Spawner để có thể tắt chúng khi Game Over
    public AsteroidSpawner asteroidSpawner;
    public StarSpawner starSpawner;

    // Tham chiếu đến các đối tượng UI (Panel)
    public GameObject gameOverUI; // Panel UI hiển thị khi thua
    public GameObject gamePlayUI; // Panel UI hiển thị khi đang chơi (chứa điểm, máu)

    // Tham chiếu đến các đối tượng Text (TextMeshPro)
    public TMP_Text gamePlayScoreText; // Text điểm số khi đang chơi
    public TMP_Text gamePlayHealthText;  // Text máu khi đang chơi
    public TMP_Text gameOverScoreText;   // Text điểm số cuối cùng trên màn hình GameOver
    public TMP_Text gameOverHighScoreText; // Text điểm cao nhất trên màn hình GameOver

    [Header("GamePlay")]
    // Biến nội bộ để theo dõi trạng thái game
    private int playerScore = 0;
    private int playerHealth = 3; // Thường được thiết lập ban đầu bởi PlayerController
    private bool isGameOver = false; // Cờ (flag) để kiểm tra game đã kết thúc chưa

    private int highScore = 0; // Biến lưu điểm cao nhất

    /// <summary>
    /// Hàm Start() được gọi 1 lần khi game bắt đầu.
    /// </summary>
    void Start()
    {
        // --- Tải High Score ---
        // PlayerPrefs là một cách đơn giản của Unity để lưu dữ liệu (như điểm cao)
        // giữa các lần chơi.
        // GetInt("HighScore", 0) nghĩa là: "Lấy giá trị 'HighScore', nếu không tìm thấy, dùng giá trị 0".
        highScore = PlayerPrefs.GetInt("HighScore", 0);

        // --- Cập nhật UI ban đầu ---
        if (gamePlayScoreText != null)
            gamePlayScoreText.text = "Score: 0";

        // Cập nhật text máu ban đầu (sẽ được PlayerController gọi lại ngay sau đó)
        if (gamePlayHealthText != null)
            gamePlayHealthText.text = "Health: " + playerHealth;

        // Đảm bảo UI GameOver tắt và UI GamePlay bật khi bắt đầu
        if (gameOverUI != null)
            gameOverUI.SetActive(false);
        if (gamePlayUI != null)
            gamePlayUI.SetActive(true);
    }

    /// <summary>
    /// Hàm công khai (public) được gọi từ các script khác (như StarBehavior) để cộng điểm.
    /// </summary>
    /// <param name="amount">Số điểm cần cộng</param>
    public void AddScore(int amount)
    {
        // Nếu game đã kết thúc, không cộng điểm nữa
        if (isGameOver) return;

        playerScore += amount; // Tăng điểm

        // Cập nhật text điểm số trên UI
        if (gamePlayScoreText != null)
            gamePlayScoreText.text = "Score: " + playerScore;
    }

    /// <summary>
    /// Hàm công khai được gọi từ PlayerController mỗi khi máu thay đổi.
    /// </summary>
    /// <param name="health">Số máu/mạng hiện tại</param>
    public void SetPlayerHealth(int health)
    {
        playerHealth = health;

        // Cập nhật text máu trên UI
        if (gamePlayHealthText != null)
            gamePlayHealthText.text = "Health: " + playerHealth;
    }

    /// <summary>
    /// Hàm công khai (public) được gọi bởi PlayerController khi hết máu.
    /// Đây là nơi xử lý tất cả logic khi kết thúc game.
    /// </summary>
    public void GameOver()
    {
        // Ngăn hàm này chạy nhiều lần (ví dụ: bị 2 thiên thạch đâm cùng lúc)
        if (isGameOver) return;
        isGameOver = true; // Đánh dấu là game đã kết thúc

        Debug.Log("Game Over!");

        // --- Dừng các Spawner ---
        // 🔹 Dừng spawn và xóa hết thiên thạch
        if (asteroidSpawner != null)
        {
            asteroidSpawner.isGameOver = true; // Báo cho Spawner dừng tạo mới
            asteroidSpawner.DestroyAllAsteroids(); // Xóa các thiên thạch còn sót lại
        }

        // 🔹 Dừng spawn và xóa hết ngôi sao
        if (starSpawner != null)
        {
            starSpawner.isGameOver = true; // Báo cho Spawner dừng tạo mới
            starSpawner.DestroyAllStars(); // Xóa các ngôi sao còn sót lại
        }

        // --- Chuyển đổi UI ---
        // 🔹 Ẩn Gameplay UI
        if (gamePlayUI != null)
            gamePlayUI.SetActive(false);

        // 🔹 Hiển thị GameOver UI
        if (gameOverUI != null)
            gameOverUI.SetActive(true);

        // --- Xử lý điểm số ---
        // 🔹 Hiển thị điểm cuối cùng
        if (gameOverScoreText != null)
            gameOverScoreText.text = "Score: " + playerScore;

        // 🔹 Cập nhật và lưu High Score
        if (playerScore > highScore) // Nếu điểm hiện tại cao hơn...
        {
            highScore = playerScore; // ...cập nhật điểm cao nhất
            PlayerPrefs.SetInt("HighScore", highScore); // Lưu giá trị mới vào PlayerPrefs
            PlayerPrefs.Save(); // (Cẩn thận: nên gọi Save() ít thôi, nhưng ở đây là hợp lý)
        }

        // 🔹 Hiển thị High Score (dù có phá kỷ lục hay không)
        if (gameOverHighScoreText != null)
            gameOverHighScoreText.text = "High Score: " + highScore;

        // 🔹 Cập nhật text máu lần cuối (thường là về 0)
        // (PlayerController có thể đã bị hủy trước khi gọi SetPlayerHealth(0))
        if (gamePlayHealthText != null)
            gamePlayHealthText.text = "Health: 0";
    }

    /// <summary>
    /// Hàm này được gán vào nút (Button) "Restart" trên UI GameOver.
    /// </summary>
    public void RestartGame()
    {
        // Tải lại (Load) Scene hiện tại
        // SceneManager.GetActiveScene().name trả về tên của Scene đang chạy
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// Hàm này được gán vào nút (Button) "Menu" trên UI GameOver.
    /// </summary>
    public void ReturnToMenu()
    {
        // Tải Scene có tên "MainMenu"
        // (Yêu cầu phải có 1 Scene tên "MainMenu" trong Build Settings)
        SceneManager.LoadScene("MainMenu");
    }
}