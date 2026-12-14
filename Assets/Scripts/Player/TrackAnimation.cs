using UnityEngine;

public class TrackAnimation : MonoBehaviour
{
    private Renderer renderer;
    private Material material;
    public float speed = 1;
    public float offset = 0;
    public float direction = 0;

    void Start()
    {
        renderer = transform.GetComponent<Renderer>();
        material = renderer.material;
    }

    private void FixedUpdate()
    {
        AnimateTrack(direction);
    }

    public void AnimateTrack(float dir)
    {

        offset = Time.time * dir * speed;
        material.mainTextureOffset = new Vector2(0, offset);

        //if (offset >= 1)
        //    offset = 0;

    }
}
