using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;



public class CharacterCustom : MonoBehaviour
{
    public  bool    stopRotation        = false;  

    [SerializeField]
     float   rotationSpeed       = 3.5f;     
     float   currentRotation_Y   = 0.01f;   


    [SerializeField] List<GameObject> headList          = new List<GameObject>();
    [SerializeField] List<GameObject> torsoList         = new List<GameObject>();
    [SerializeField] List<GameObject> hipsList          = new List<GameObject>();

    
     int currentHeadIndex        = 0;
     int currentTorsoIndex       = 0;
     int currentHipsIndex        = 0;

     void Update()
    {
        CharaterRotation();
    }

   
    public void NextPart(Define.DefaultPart partType, bool isNext)
    {
        // 부위 타입에 맞게 변경
        switch (partType)
        {
            case Define.DefaultPart.Head:
                ChangePart(headList, ref currentHeadIndex, isNext);
                break;
            case Define.DefaultPart.Torso:
                ChangePart(torsoList, ref currentTorsoIndex, isNext);
                break;
            case Define.DefaultPart.Hips:
                ChangePart(hipsList, ref currentHipsIndex, isNext);
                break;
        }
    }

 
    public void SaveCustom()
    {
       
        Managers.Game.DefaultPart = new Dictionary<Define.DefaultPart, SkinnedData>();

      
        Managers.Game.DefaultPart.Add(Define.DefaultPart.Head, SetSkinned(headList[currentHeadIndex]));
        Managers.Game.DefaultPart.Add(Define.DefaultPart.Torso, SetSkinned(torsoList[currentTorsoIndex]));
        Managers.Game.DefaultPart.Add(Define.DefaultPart.Hips, SetSkinned(hipsList[currentHipsIndex]));
    }

  
     void CharaterRotation()
    {
       
        if (stopRotation == true) return;

        
        if (Input.GetMouseButtonDown(0) == true || Input.GetMouseButtonDown(1) == true)
        {
            if (EventSystem.current.IsPointerOverGameObject())
                return;
        }

      
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D) || 
            Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow))
        {
            SetRotation(-Input.GetAxis("Horizontal"));
        }
        else if (Input.GetMouseButton(0) || Input.GetMouseButton(1))
        {
            SetRotation(-Input.GetAxis("Mouse X"));
        }
    }


     void SetRotation(float horizontal)
    {
        currentRotation_Y += horizontal * rotationSpeed;
        
        transform.localRotation = Quaternion.Euler(0f, currentRotation_Y, 0f);
    }

 
     void ChangePart(List<GameObject> partList, ref int currentIndex, bool isNext)
    {
        
        partList[currentIndex].SetActive(false);


        if (isNext == true)
        {
            currentIndex++;

           
            if (currentIndex >= partList.Count)
                currentIndex = 0;
        }
        else
        {
            currentIndex--;

         
            if (currentIndex < 0)
                currentIndex = partList.Count - 1;
        }

       
        partList[currentIndex].SetActive(true);
    }

   
     SkinnedData SetSkinned(GameObject skinnedObject)
    {
      
        SkinnedMeshRenderer skinnedMesh = skinnedObject.GetComponent<SkinnedMeshRenderer>();

     
        SkinnedData skinned = new SkinnedData(){
            sharedMeshName = skinnedMesh.name,
            bounds = skinnedMesh.localBounds,
            rootBoneName = skinnedMesh.rootBone.name,
        };

     
        skinned.bones = new List<string>();
        foreach(Transform child in skinnedMesh.bones)
            skinned.bones.Add(child.name);
        
        return skinned;
    }
}
