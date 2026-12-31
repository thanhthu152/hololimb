using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    public float speed = 10f;
    public TMP_Text scoreText;

    Rigidbody rb;
    float moveX, moveZ;
    int score;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        moveX = Input.GetAxis("Horizontal");
        moveZ = Input.GetAxis("Vertical");

        // Restart if the ball falls off the ground
        if (transform.position.y < -10f)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void FixedUpdate()
    {
        rb.AddForce(new Vector3(moveX, 0f, moveZ) * speed);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Pickup"))
        {
            other.gameObject.SetActive(false);
            score++;
            if (scoreText != null) scoreText.text = "Score: " + score;
        }
    }
}