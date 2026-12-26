using System;

namespace CnoExtensions
{
    // Display-only hysteresis. Inputs already arrive strongest first within
    // each state. Move only last frame's visible emitters up that same state.
    sealed class EmitterOrder
    {
        struct Candidate {public int index,level;public float score;}
        Candidate[] order=new Candidate[24];
        readonly object[] visible=new object[16];
        int retained,total;
        public int this[int rank] {get{return order[rank].index;}}
        public void Reset(){
            total=0;
            BeginVisible();
        }
        // Drop all old identities once the current frame has been ranked.
        public void BeginVisible(){
            Array.Clear(visible,0,retained);
            retained=0;
        }
        public void BeginRanking(){total=0;}
        public void Add(int index,object unit,int level,float strength){
            float margin=0;
            if(unit!=null)for(int j=0;j<retained;j++){
                if(!ReferenceEquals(visible[j],unit))continue;
                margin=j==0?.04f:.02f;
                break;
            }
            if(total==order.Length)Array.Resize(ref order,total*2);
            int i=total++;
            float score=strength+margin;
            while(margin>0 && i>0 && order[i-1].level==level && order[i-1].score<score){
                order[i]=order[i-1];i--;
            }
            order[i]=new Candidate{index=index,level=level,score=score};
        }
        public void Remember(object unit){
            if(unit!=null && retained<visible.Length)visible[retained++]=unit;
        }
    }

    // Store readings until the angular filter has run. The display limit
    // applies to visible symbols, not to the first sixteen sensor readings.
    sealed class ScopeReturns
    {
        public struct Return {
            public float bearing,radius;
            public int priority,trend;
            public string id;
            public object emitter;
            public float strength;
        }
        Return[] items=new Return[16];
        public int Count { get; private set; }
        public Return this[int index] { get {return items[index];} }
        public void Clear(){Array.Clear(items,0,Count);Count=0;}

        public void Add(float bearing,float radius,int priority,string id,object emitter=null,float strength=0,int trend=0){
            if(float.IsNaN(bearing)||float.IsInfinity(bearing)||float.IsNaN(radius)||float.IsInfinity(radius))return;
            // Stable ties keep equal-strength symbols from swapping each frame.
            int low=0,high=Count;
            while(low<high){
                int mid=(low+high)/2;
                Return prev=items[mid];
                if(prev.priority>priority || (prev.priority==priority && prev.radius<=radius))low=mid+1;
                else high=mid;
            }
            if(Count==items.Length)Array.Resize(ref items,Count*2);
            if(low<Count)Array.Copy(items,low,items,low+1,Count-low);
            items[low]=new Return{bearing=bearing,radius=radius,priority=priority,id=id,emitter=emitter,strength=strength,trend=trend};
            Count++;
        }
    }
}
