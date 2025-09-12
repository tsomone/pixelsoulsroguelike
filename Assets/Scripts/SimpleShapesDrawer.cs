// using UnityEngine;
// using Drawing;
//
// public class SimpleShapesDrawer : MonoBehaviour
// {
//     [Header("Shape Colors")]
//     public Color lineColor = Color.red;
//     public Color circleColor = Color.blue;
//     public Color rectangleColor = Color.green;
//     public Color arrowColor = Color.yellow;
//     
//     [Header("Shape Properties")]
//     public float circleRadius = 2f;
//     public Vector2 rectangleSize = new Vector2(3f, 2f);
//     public float arrowLength = 3f;
//     
//     void Update()
//     {
//         using (Draw.WithColor(Color.white))
//         {
//             // Draw a simple line
//             Vector3 lineStart = transform.position + Vector3.left * 2;
//             Vector3 lineEnd = transform.position + Vector3.right * 2;
//             using (Draw.WithColor(lineColor))
//             {
//                 Draw.Line(lineStart, lineEnd);
//             }
//             
//             // Draw a circle
//             Vector3 circleCenter = transform.position + Vector3.up * 3;
//             using (Draw.WithColor(circleColor))
//             {
//                 Draw.WireCircle(circleCenter, Vector3.forward, circleRadius);
//             }
//             
//             // Draw a wire rectangle
//             Vector3 rectCenter = transform.position + Vector3.down * 3;
//             using (Draw.WithColor(rectangleColor))
//             {
//                 Rect rect = new Rect(rectCenter.x - rectangleSize.x/2, rectCenter.y - rectangleSize.y/2, 
//                                    rectangleSize.x, rectangleSize.y);
//                 Draw.WireRectangle(rect);
//             }
//             
//             // Draw a filled rectangle
//             Vector3 filledRectCenter = transform.position + Vector3.left * 5;
//             using (Draw.WithColor(rectangleColor * 0.5f))
//             {
//                 Rect filledRect = new Rect(filledRectCenter.x - rectangleSize.x/2, 
//                                          filledRectCenter.y - rectangleSize.y/2, 
//                                          rectangleSize.x, rectangleSize.y);
//                 Draw.SolidRectangle(filledRect);
//             }
//             
//             // Draw an arrow
//             Vector3 arrowStart = transform.position + Vector3.right * 4;
//             Vector3 arrowDirection = Vector3.up * arrowLength;
//             using (Draw.WithColor(arrowColor))
//             {
//                 Draw.Arrow(arrowStart, arrowStart + arrowDirection);
//             }
//             
//             // Draw a polyline (connected line segments)
//             Vector3[] polylinePoints = {
//                 transform.position + new Vector3(-1, -1, 0),
//                 transform.position + new Vector3(0, -2, 0),
//                 transform.position + new Vector3(1, -1, 0),
//                 transform.position + new Vector3(0, -0.5f, 0)
//             };
//             using (Draw.WithColor(Color.magenta))
//             {
//                 for (int i = 0; i < polylinePoints.Length - 1; i++)
//                 {
//                     Draw.Line(polylinePoints[i], polylinePoints[i + 1]);
//                 }
//             }
//             
//             // Draw a wireframe sphere
//             Vector3 sphereCenter = transform.position + Vector3.right * 6;
//             using (Draw.WithColor(Color.cyan))
//             {
//                 Draw.WireSphere(sphereCenter, circleRadius * 0.5f);
//             }
//             
//             // Draw a solid circle
//             Vector3 solidCircleCenter = transform.position + Vector3.down * 6;
//             using (Draw.WithColor(Color.red * 0.5f))
//             {
//                 Draw.SolidCircle(solidCircleCenter, Vector3.forward, circleRadius * 0.5f);
//             }
//         }
//     }
//     
//     // Alternative: Draw in OnDrawGizmos for editor-only visualization
//     void OnDrawGizmos()
//     {
//         Vector3 pos = transform.position;
//         
//         using (Draw.WithColor(Color.white))
//         {
//             // Draw a cross at the object's position
//             Draw.Line(pos + Vector3.left * 0.5f, pos + Vector3.right * 0.5f);
//             Draw.Line(pos + Vector3.down * 0.5f, pos + Vector3.up * 0.5f);
//             
//             // Draw text label (if available in your ALINE version)
//             // Some versions might not have Label2D, so comment out if needed
//             // Draw.Label2D(pos + Vector3.up * 4, "ALINE Shapes Demo");
//         }
//     }
//     
//     // Simpler version with basic shapes
//     void DrawBasicShapes()
//     {
//         Vector3 pos = transform.position;
//         
//         // Set color context and draw multiple shapes
//         using (Draw.WithColor(Color.red))
//         {
//             // Simple line
//             Draw.Line(pos, pos + Vector3.right * 2);
//             
//             // Wire circle
//             Draw.Circle(pos + Vector3.up * 2, Vector3.forward, 1f);
//             
//             // Solid disc (filled circle for 2D)
//             Draw.SolidDisc(pos + Vector3.down * 2, Vector3.forward, 0.8f);
//         }
//         
//         using (Draw.WithColor(Color.blue))
//         {
//             // Wire cube (acts like rectangle in 2D)
//             Vector3 cubeSize = new Vector3(2, 1.5f, 0);
//             Draw.WireCube(pos + Vector3.right * 3, cubeSize);
//             
//             // Solid cube (filled rectangle in 2D)
//             Draw.SolidCube(pos + new Vector3(3, 2, 0), cubeSize);
//         }
//     }
// }