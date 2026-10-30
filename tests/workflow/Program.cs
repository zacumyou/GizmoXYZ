using GizmoXYZ;
int checks=0;
void Equal(double actual,double expected){checks++;if(Math.Abs(actual-expected)>1e-9)throw new Exception($"{actual} != {expected}");}
Equal(MoveSnap.Apply(1.234,0),1.234);
Equal(MoveSnap.Apply(.26,.1),.3);
Equal(MoveSnap.Apply(-.26,.1),-.3);
Equal(MoveSnap.Apply(.25,.5),.5);
Equal(MoveSnap.Apply(-.25,.5),-.5);
Equal(MoveSnap.Apply(0,5),0);
Equal(MoveSnap.Apply(7.6,5),10);
// Quantize displacement, preserving the original off-grid position and local axis.
Equal(3.17+MoveSnap.Apply(1.2,1),4.17);
Equal(MoveSnap.Apply(MoveSnap.Apply(2.3,.5),.5),2.5);
Console.WriteLine($"PASS: {checks} movement snap checks");
