using TMPro;
using UnityEngine;
namespace BeatWizards
{
    public sealed class CityAmbient : MonoBehaviour
    {
        public GameFlow flow;
        public Transform[] people;
        public TextMeshPro[] labels;
        public string[] lines={"Another quiet evening?","Define quiet.","The wall has heard worse.","I ordered soup, not meteors."};
        public float talkEverySeconds=5,bobSpeed=2,bobHeight=.04f;
        private Vector3[] origins;private float elapsed;private int speaker,line;
        private void Start(){origins=new Vector3[people.Length];for(int i=0;i<people.Length;i++)origins[i]=people[i].localPosition;}
        private void Update()
        {
            bool city=flow.State==FlowState.City||flow.State==FlowState.MainMenu;
            if(!city||flow.Paused)return;
            elapsed+=Time.unscaledDeltaTime;
            for(int i=0;i<people.Length;i++)people[i].localPosition=origins[i]+Vector3.up*Mathf.Sin(elapsed*bobSpeed+i)*bobHeight;
            if(elapsed<talkEverySeconds)return;elapsed=0;
            foreach(TextMeshPro label in labels)label.text="";
            if(lines.Length>0&&labels.Length>0){labels[speaker++%labels.Length].text=lines[line++%lines.Length];}
        }
    }
}
