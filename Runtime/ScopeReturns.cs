using System;

namespace CnoExtensions
{
    // Store readings until the angular filter has run. The display limit
    // applies to visible symbols, not to the first sixteen sensor readings.
    sealed class ScopeReturns
    {
        public struct Return {
            public float bearing,radius;
            public int priority;
            public string id;
        }
        Return[] items=new Return[16];
        public int Count { get; private set; }
        public Return this[int index] { get {return items[index];} }
        public void Clear(){Count=0;}

        public void Add(float bearing,float radius,int priority,string id){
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
            items[low]=new Return{bearing=bearing,radius=radius,priority=priority,id=id};
            Count++;
        }
    }
}
