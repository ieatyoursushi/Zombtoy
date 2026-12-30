using UnityEngine;
using UnityEngine.UI;

public sealed partial class Armory
{
    static readonly string[] names = {
        "Health potion", "Ammo", "Mana bottle",
        "Zombunny", "Zombear", "Hellephant", "Zomduck", "Zomclown", "Mini Clown",
        "Jack", "Giant Zombunny", "Giant Zombear", "Giant Hellephant", "Titan Zombunny"
    };
    static readonly string[] notes = {
        "Restores up to 100 health. Pick it up after taking damage.",
        "Refills your equipped weapons. +3 rockets and +1 sniper round.",
        "Restores up to 250 mana. A bright pulse above your health bar marks the pickup.",
        "A close-range pursuer. Keep moving and line up several for a single Cryo shot.",
        "A fragile melee toy. Thin out the pack before it surrounds you.",
        "A sturdy pursuer. Slow it with ice to give yourself room to reload.",
        "Explodes at close range. Break away before it reaches you.",
        "Immune to rocket blasts. Use bullets or lightning and dodge the fireballs.",
        "Small and blast-immune. Take out groups with a sweep of flame.",
        "Jack can target nearby supplies. Dodge the ring. Night Knit stuns and drains mana. Classic drops mines and weakens your attacks.",
        "A heavy pursuer. A direct rocket hit can push it back.",
        "A tough bear. Chain Lightning buys time when several rush you.",
        "Too heavy for rocket knockback. Use lightning to stop its advance.",
        "Dodge the marked rockets and thrown Zomduck. A cyan shield at half HP unlocks the charged beam and blocks stuns."
    };

    void GuideTabs(int tab)
    {
        ButtonAt(page,"Player",-370,300,340,72,Stats,tab==0);
        ButtonAt(page,"Items",0,300,340,72,()=>Guide(false),tab==1);
        ButtonAt(page,"Enemies",370,300,340,72,()=>Guide(true),tab==2);
    }

    void Guide(bool enemies)
    {
        NewPage();
        Style(statsTab,true);
        GuideTabs(enemies?2:1);
        int first=enemies?3:0, count=enemies?names.Length-3:3;
        var tiles=new Button[count];
        var image=Rect(page,"Replica",165,-44,495,455).gameObject.AddComponent<RawImage>();
        var viewer=image.gameObject.AddComponent<WeaponPreview>();
        Label(page,"DRAG TO ROTATE",165,-318,500,22,Dim,false,true);
        Box(page,"Guide card",653,-77,460,575,Ink);
        var heading=Label(page,"",653,118,410,47,Color.white,true,false,136);
        var stats=Label(page,"",653,7,410,30,Gold,false,false,100);
        var notesText=Label(page,"",653,-179,410,32,Dim,false,false,235);
        notesText.alignment=TextAnchor.UpperLeft;
        void Select(int i)
        {
            for(int k=0;k<count;k++) Style(tiles[k],k==i);
            int id=first+i;
            var prefab=catalog.guideModels[id];
            viewer.Replica(prefab);
            heading.text=names[id];
            notesText.text=notes[id];
            var actor=prefab.GetComponent<EnemyHealth>();
            stats.text=actor ? $"{actor.startingHealth} HP    +{actor.scoreValue} points\n+{actor.manaReward} mana" :
                new[]{"+3 points","+1 point","+2 points"}[id];
        }
        for(int i=0;i<count;i++)
        {
            int index=i;
            float x=enemies ? -690+400*(i%2) : -493;
            float y=enemies ? 154-94*(i/2) : 86-i*154;
            tiles[i]=ButtonAt(page,names[first+i],x,y,enemies?380:707,enemies?76:130,()=>Select(index));
        }
        Select(0);
    }
}
