using UnityEngine;

public class MeleeSweepEffect : MonoBehaviour
{
    public float duracao=0.35f;
    float age;
    MeshRenderer meshRenderer;
    MaterialPropertyBlock block;
    void Awake(){meshRenderer=GetComponent<MeshRenderer>();block=new MaterialPropertyBlock();}
    void Update()
    {
        age+=Time.deltaTime;
        transform.Rotate(Vector3.up,180*Time.deltaTime,Space.Self);
        if(meshRenderer!=null){block.SetColor("_BaseColor",new Color(1,0.91f,0.7f,Mathf.Clamp01(1-age/duracao)*0.6f));meshRenderer.SetPropertyBlock(block);}
        if(age>=duracao)Destroy(gameObject);
    }
}
