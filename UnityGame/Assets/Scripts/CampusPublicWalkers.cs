using UnityEngine;

internal sealed class CampusPublicWalkers : MonoBehaviour
{
    const int PeoplePerSide=7;
    const int DogTileWidth=24, DogTileHeight=17;
    // Recycle sidewalk walkers beyond the playable camera view.
    const float MinZ=-119.35f, MaxZ=119.35f, RouteLength=MaxZ-MinZ;
    static readonly Vector3 StreetAxis=new Vector3(CampusTraffic.Slope,0,1).normalized;
    static readonly Vector3 CurbNormal=new(StreetAxis.z,0,-StreetAxis.x);
    readonly Sprite[,,] dogFrames=new Sprite[3,3,4];
    readonly Walker[] walkers=new Walker[PeoplePerSide*2];
    Texture2D dogSheet;
    Material dogMaterial,lineMaterial;

    sealed class Walker
    {
        internal CampusActor person;
        internal SpriteRenderer dog;
        internal LineRenderer lead;
        internal int breed,direction;
        internal float progress,speed,lane,clock;
    }

    void Start()
    {
        dogSheet=Resources.Load<Texture2D>("CampusArt/campus-dogs");
        dogMaterial=new Material(Resources.Load<Shader>("Shaders/StudentPixel"));
        lineMaterial=new Material(Resources.Load<Shader>("Shaders/CampusSignals"));
        var random=new System.Random(8926);
        for(int i=0;i<walkers.Length;i++){
            int side=i/PeoplePerSide,rank=i%PeoplePerSide;
            var walker=new Walker{direction=side==0?1:-1,lane=side==0?-5.45f:-6.68f,
                progress=(rank+.28f+side*.37f)*(RouteLength/PeoplePerSide),
                speed=.71f+(float)random.NextDouble()*.38f,breed=(i/3+side)%3};
            walker.person=CampusSprites.Student(transform,(i*5+4)%CampusSprites.LookCount,
                Place(walker),1.25f+(i%5)*.069f);
            walker.person.IsStudent=false;
            walker.person.Selectable=false;
            walker.person.name="Прохожий на городском тротуаре";
            walker.person.Activity="Гуляет по улице";
            if(i%3==0 || i==10)BuildDog(walker);
            walkers[i]=walker;
        }
    }

    void BuildDog(Walker walker)
    {
        var pet=new GameObject("Собака прохожего"){layer=gameObject.layer};
        pet.transform.SetParent(transform,false);
        walker.dog=pet.AddComponent<SpriteRenderer>();
        walker.dog.sharedMaterial=dogMaterial;
        walker.dog.spriteSortPoint=SpriteSortPoint.Pivot;
        walker.dog.sprite=Dog(walker.breed,0,0);
        var leash=new GameObject("Поводок"){layer=gameObject.layer};
        leash.transform.SetParent(pet.transform,false);
        var line=leash.AddComponent<LineRenderer>();
        line.sharedMaterial=lineMaterial;
        line.positionCount=3;
        line.widthMultiplier=.015f;
        line.startColor=new Color32(76,62,69,255);
        line.endColor=new Color32(56,44,55,255);
        line.textureMode=LineTextureMode.Stretch;
        line.numCapVertices=0;
        walker.lead=line;
    }

    Sprite Dog(int breed,int direction,int frame)
    {
        frame&=3;
        var sprite=dogFrames[breed,direction,frame];
        if(sprite)return sprite;
        var tile=new Rect(frame*DogTileWidth,dogSheet.height-(breed*3+direction+1)*DogTileHeight,DogTileWidth,DogTileHeight);
        return dogFrames[breed,direction,frame]=Sprite.Create(dogSheet,tile,new Vector2(.5f,.045f),30,0,SpriteMeshType.FullRect);
    }

    static Vector3 Place(Walker walker,float? progress=null)
    {
        float distance=progress??walker.progress;
        float z=walker.direction>0?MinZ+distance:MaxZ-distance;
        float shelter=Mathf.Clamp01(1-Mathf.Abs(z-CampusTraffic.StopZ(2))/4.3f);
        float lane=walker.direction>0?Mathf.Lerp(walker.lane,-4.87f,Mathf.SmoothStep(0,1,shelter)):walker.lane;
        float pavement=shelter>.35f && lane>-6.24f?.218f:.174f;
        return CampusTraffic.Road(z,lane,pavement);
    }

    void Update()
    {
        var camera=CampusWorld.ActiveCamera;
        if(!camera)return;
        float dt=Mathf.Min(Time.deltaTime,.10f);
        foreach(var walker in walkers){
            float step=dt*walker.speed;
            foreach(var ahead in walkers){
                if(ahead==walker || ahead.direction!=walker.direction)continue;
                float gap=Mathf.Repeat(ahead.progress-walker.progress,RouteLength);
                step=Mathf.Min(step,Mathf.Max(0,gap-2.1f));
            }
            float proposed=Mathf.Repeat(walker.progress+step,RouteLength);
            Vector3 feet=Place(walker,proposed);
            Vector3 start=walker.person.transform.position;
            if(proposed>=walker.progress){
                var look=Place(walker,Mathf.Min(RouteLength,proposed+1.47f));
                var reached=CampusPedestrians.Advance(walker.person,start,feet,step*1.17f,CampusPedestrians.OutdoorGap,look);
                float longitudinal=Vector3.Dot(reached-start,StreetAxis)*walker.direction;
                walker.progress=(reached-feet).sqrMagnitude<.000005f?proposed:
                    Mathf.MoveTowards(walker.progress,proposed,Mathf.Max(0,longitudinal)*StreetAxis.z);
                step=Vector3.Distance(start,reached);
                feet=reached;
            }else{
                walker.progress=proposed;
                CampusPedestrians.Stop(walker.person);
            }
            walker.clock+=step/walker.speed;
            CampusCommute.Step(walker.person,feet,"Гуляет по городскому тротуару",camera,step>.001f);
            if(!walker.dog)continue;
            var tangent=StreetAxis*walker.direction;
            // The dog stays landward of the curb near the bus shelter.
            float lateral=walker.direction>0?-.23f:.22f;
            float stride=.53f+Mathf.Sin(walker.clock*4+walker.breed)*.08f;
            var dog=feet+CurbNormal*lateral+tangent*stride;
            walker.dog.transform.SetPositionAndRotation(dog,Quaternion.Euler(0,camera.transform.eulerAngles.y,0));
            float size=walker.breed switch{0=>.79f,1=>.71f,_=>1f};
            walker.dog.transform.localScale=new Vector3(size,size/Mathf.Max(.53f,camera.transform.up.y),size);
            float across=Vector3.Dot(camera.transform.right,tangent),forward=Vector3.Dot(camera.transform.forward,tangent);
            int view=Mathf.Abs(across)>.35f?0:forward>0?2:1;
            walker.dog.sprite=Dog(walker.breed,view,(int)(walker.clock*7.4f));
            walker.dog.flipX=view==0 && across<0;
            Vector3 hand=feet+CurbNormal*lateral*.50f+Vector3.up*.63f;
            Vector3 collar=dog+tangent*.15f+Vector3.up*.26f*size;
            walker.lead.SetPosition(0,hand);
            walker.lead.SetPosition(1,Vector3.Lerp(hand,collar,.48f)-Vector3.up*.07f);
            walker.lead.SetPosition(2,collar);
        }
    }

    void OnDestroy()
    {
        foreach(var sprite in dogFrames)if(sprite)Destroy(sprite);
        if(dogMaterial)Destroy(dogMaterial);
        if(lineMaterial)Destroy(lineMaterial);
    }
}
