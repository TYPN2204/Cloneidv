using UnityEngine;
public class Target : MonoBehaviour
{
    public int id;
    public GameObject check;
    public GameObject sparkle;

    private void Start()
    {
        this.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 1f);
    }

    public void targetCheck(int id)
    {
        foreach (var target in FindObjectOfType<Spawner>().selectedTargets)
        {
            if (target.GetComponent<Target>().id == id)
            {
                FindObjectOfType<Spawner>().selectedTargets.Remove(target);
                if (FindObjectOfType<Spawner>().selectedTargets.Count == 0)
                {
                    FindObjectOfType<GameManager>().GameOver();
                }
                break;
            }
        }
        Vector3 pos = transform.position;
        pos.z = transform.position.z-1;
        Instantiate(check, pos, Quaternion.identity);
        Instantiate(sparkle, pos, Quaternion.identity);
        this.GetComponent<SpriteRenderer>().color = new Color(0.39f, 0.39f, 0.39f, 1f);
    }
}
