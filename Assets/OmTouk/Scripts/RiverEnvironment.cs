using UnityEngine;
using UnityEngine.Splines;

namespace OmTouk.World
{
    /// <summary>
    /// Phase 0 settings holder for the Om Touk river environment.
    /// This component contains DATA ONLY (no runtime behaviour). The river water mesh,
    /// riverbanks and terrain are generated in the Editor from the <see cref="riverSpline"/>
    /// centreline by <c>OmTouk.WorldEditor.RiverEnvironmentGenerator</c> and saved as mesh assets,
    /// so the environment is visible without entering Play Mode.
    ///
    /// Keep the transform of this GameObject at position (0,0,0), rotation (0,0,0), scale (1,1,1).
    /// </summary>
    [DisallowMultipleComponent]
    public class RiverEnvironment : MonoBehaviour
    {
        [Header("Scene references (assigned by the scene builder)")]
        public SplineContainer riverSpline;
        public MeshFilter waterFilter;
        public MeshFilter landFilter;

        [Header("River")]
        [Tooltip("Average visible width of the water surface in metres.")]
        [Min(5f)] public float riverWidth = 50f;
        [Tooltip("Gradual half-amplitude of river width variation along the course (e.g. 7.5 m gives ~45-60 m).")]
        [Min(0f)] public float riverWidthVariation = 7.5f;
        [Tooltip("World-space Y of the (constant) water surface.")]
        public float waterLevel = 0f;
        [Tooltip("Extra water width hidden under each bank so the water always meets the ground without gaps.")]
        [Min(0f)] public float waterEdgeOverlap = 2.5f;
        [Tooltip("Distance in metres between water cross-sections along the spline.")]
        [Min(1f)] public float waterRowSpacing = 4f;
        [Tooltip("Vertices across the river width.")]
        [Range(2, 32)] public int waterColumns = 8;
        [Tooltip("Length of the original river profile in metres. Set to zero to fit the profile to the full spline.")]
        [Min(0f)] public float originalProfileLength;

        [Header("Ground Elevation and Riverbanks")]
        [Tooltip("Nominal height of the surrounding ground above the water surface (metres).")]
        [Min(0.5f)] public float landHeight = 4f;
        [Tooltip("Default riverbank slope relative to horizontal (degrees).")]
        [Range(20f, 65f)] public float bankSlopeAngle = 40f;
        [Tooltip("Gradual slope variation (+/- degrees) along the riverbanks.")]
        [Range(0f, 15f)] public float bankSlopeVariation = 5f;
        [Tooltip("Subtle natural shoreline undulation in metres (0 = uniform canal edge).")]
        [Range(0f, 5f)] public float shorelineVariation = 1.8f;
        [Tooltip("Depth of the (hidden) river bed below the water surface.")]
        [Min(0.3f)] public float riverbedDepth = 1.5f;
        [Tooltip("Width of the sand coloured strip along the waterline.")]
        [Min(0f)] public float sandWidth = 1.6f;
        [Tooltip("Width of the soil coloured strip above the sand.")]
        [Min(0f)] public float soilWidth = 2.0f;

        [Header("Compact Terrain Footprint")]
        [Tooltip("Base surrounding land width measured outward from the visible river edge (including the riverbank slope).")]
        [Min(15f)] public float terrainBaseWidth = 36f;
        [Tooltip("Additional gradual land width in selected pockets for future villages and agricultural zones.")]
        [Min(0f)] public float terrainExtraWidth = 22f;
        [Tooltip("Terrain extension beyond the beginning and end of the river (metres).")]
        [Min(5f)] public float terrainEndExtension = 30f;
        [Tooltip("Size of the coarse terrain cells in metres.")]
        [Min(4f)] public float coarseCellSize = 8f;
        [Tooltip("Each coarse cell near the riverbanks is split into N x N finer cells.")]
        [Range(1, 8)] public int fineSubdivisions = 6;
        [Tooltip("Distance beyond the bank where terrain switches from fine to coarse cells.")]
        [Min(4f)] public float fineBandWidth = 16f;
        [Tooltip("Amplitude of subtle ground undulation away from the riverbanks (0 = perfectly flat).")]
        [Min(0f)] public float noiseAmplitude = 0.35f;
        [Min(10f)] public float noiseScale = 110f;
        public int noiseSeed = 7;
        [Tooltip("Scale of subtle grass colour variation.")]
        [Min(5f)] public float grassPatchScale = 65f;

        [Header("Materials")]
        public Material waterMaterial;
        public Material grassLightMaterial;
        public Material grassDarkMaterial;
        public Material sandMaterial;
        public Material soilMaterial;

        [Header("Editing")]
        [Tooltip("Regenerate the meshes automatically shortly after the spline is edited in the Scene View.")]
        public bool autoRegenerate = true;

        [Header("Last generation info (read only)")]
        public float lastCenterlineLength;
        public float lastMinWidth;
        public float lastMaxWidth;
        public int lastLandTriangles;
        public int lastWaterTriangles;
        public float lastMinBendRadius;
    }
}
