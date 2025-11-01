using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;


namespace UnityVolumeRendering
{
    /// <summary>
    /// This is a basic runtime GUI, that can be used during play mode.
    /// You can import datasets, and edit them.
    /// Add this component to an empty GameObject in your scene (it's already in the test scene) and click play to see the GUI.
    /// </summary>
    public class RuntimeGUI : MonoBehaviour
    {
public GameObject nervousSystem;
public GameObject cardiovascularSystem;
public GameObject musculoskeletalSystem;
public GameObject mouthDentalSystem;
// === Curved MPR fields ===
List<Vector3> curvePoints = new List<Vector3>();
bool curvePlacementMode = false;

		public enum SystemType { Nervous, Cardiovascular, Musculoskeletal, MouthDental }

        private void OnGUI()
        {
            GUILayout.BeginVertical();

             // Show dataset import buttons

            if (GUILayout.Button("Import DICOM dataset"))
            {
                RuntimeFileBrowser.ShowOpenDirectoryDialog(OnOpenDICOMDatasetResultAsync);
            }

            if (GUILayout.Button("Import NIFTI dataset"))
            {
                RuntimeFileBrowser.ShowOpenFileDialog(OnOpenNIFTIDatasetResultAsync);
            }
GUILayout.Space(10);
GUILayout.Label("Show anatomical systems:");

if (GUILayout.Button("Nervous system"))
    ShowSystem(SystemType.Nervous); // (or just directly show brain+spinal cord if needed)

if (GUILayout.Button("Cardiovascular system"))
    ShowSystem(SystemType.Cardiovascular);

if (GUILayout.Button("Musculoskeletal system"))
    ShowSystem(SystemType.Musculoskeletal);

if (GUILayout.Button("Mouth/Dental"))
    ShowSystem(SystemType.MouthDental);

GUILayout.Space(10);

GUILayout.Label("Curved MPR Tools");
if(GUILayout.Button("Add Curve Point")) {
    curvePlacementMode = true;
}
if(GUILayout.Button("Run Curved MPR")) {
    curvePlacementMode = false;
    RunCurvedMPR();
}
if(GUILayout.Button("Clear Curve")) {
    curvePoints.Clear();
    curvePlacementMode = false;
}


            // Show button for opening the dataset editor (for changing the visualisation)
            if (GameObject.FindObjectOfType<VolumeRenderedObject>() != null && GUILayout.Button("Edit imported dataset"))
            {
                EditVolumeGUI.ShowWindow(GameObject.FindObjectOfType<VolumeRenderedObject>());
            }

            // Show button for creating a slicing plane if not present
            if (GameObject.FindObjectOfType<SlicingPlane>() == null && GUILayout.Button("Create slicing plane"))
            {
                // Attach the slicing plane to the selected data object—change as needed for your class name!
                GameObject.FindObjectOfType<VolumeRenderedObject>().CreateSlicingPlane();
            }
            // Show button for opening the slicing plane editor (for changing the orientation and position)
            if (GameObject.FindObjectOfType<SlicingPlane>() != null && GUILayout.Button("Edit slicing plane"))
            {
                EditSliceGUI.ShowWindow(GameObject.FindObjectOfType<SlicingPlane>());
            }
            

            GUILayout.EndVertical();
        }
        
        void Update()
{
    if (curvePlacementMode && Input.GetMouseButtonDown(0))
    {
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = 10f; // Set to distance from the camera (try different values based on your scene setup)
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(mousePos);
        curvePoints.Add(worldPos);
    }
}


        void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            foreach (Vector3 pt in curvePoints)
                Gizmos.DrawSphere(pt, 0.5f); // adjust size as needed

            // Optionally draw lines between points:
            for(int i=1; i<curvePoints.Count; ++i)
                Gizmos.DrawLine(curvePoints[i-1], curvePoints[i]);
        }
        void RunCurvedMPR() {
            if(curvePoints.Count < 2) { Debug.LogWarning("Pick MORE curve points!"); return; }
            var volObj = GameObject.FindObjectOfType<VolumeRenderedObject>();
            if(volObj == null) { Debug.LogWarning("No model loaded!"); return; }
            List<Texture2D> slices = new List<Texture2D>();
            for(int i=1; i<curvePoints.Count; ++i) {
                Vector3 A = curvePoints[i-1];
                Vector3 B = curvePoints[i];
                Vector3 normal = (B - A).normalized;
                Texture2D slice = VolumeRenderedObject.ExtractSlice(volObj, A, normal); // This is the magic tool you add next
                slices.Add(slice);
            }
            // Show in UI or Gallery (can be logged for now)
        }



private void ShowSystem(SystemType type)
{
    // Hide all systems first
    if (nervousSystem) nervousSystem.SetActive(false);
    if (cardiovascularSystem) cardiovascularSystem.SetActive(false);
    if (musculoskeletalSystem) musculoskeletalSystem.SetActive(false);
    if (mouthDentalSystem) mouthDentalSystem.SetActive(false);

    GameObject activeSystem = null;
    switch (type)
    {
        case SystemType.Nervous: activeSystem = nervousSystem; break;
        // the rest are unchanged
    }

    if (activeSystem)
    {
        activeSystem.SetActive(true);

        // Try to get VolumeRenderedObject
        var vObj = activeSystem.GetComponent<VolumeRenderedObject>();
        if (vObj != null)
        {
            EditVolumeGUI.ShowWindow(vObj);
        }
        else
        {
            Debug.LogWarning("No VolumeRenderedObject on selected system!");
        }
    }
}


        private async void OnOpenPARDatasetResultAsync(RuntimeFileBrowser.DialogResult result)
        {
            if (!result.cancelled)
            {
                Debug.Log("Async dataset load. Hold on.");

                DespawnAllDatasets();
                string filePath = result.path;
                IImageFileImporter parimporter = ImporterFactory.CreateImageFileImporter(ImageFileFormat.VASP);
                VolumeDataset dataset = await parimporter.ImportAsync(filePath);
                if (dataset != null)
                {
                    await VolumeObjectFactory.CreateObjectAsync(dataset);
                }
            }
        }

        private async void OnOpenRAWDatasetResultAsync(RuntimeFileBrowser.DialogResult result)
        {
            if (!result.cancelled)
            {
                Debug.Log("Async dataset load. Hold on.");

                // We'll only allow one dataset at a time in the runtime GUI (for simplicity)
                DespawnAllDatasets();

                // Did the user try to import an .ini-file? Open the corresponding .raw file instead
                string filePath = result.path;
                if (System.IO.Path.GetExtension(filePath) == ".ini")
                    filePath = filePath.Substring(0, filePath.Length - 4);

                // Parse .ini file
                DatasetIniData initData = DatasetIniReader.ParseIniFile(filePath + ".ini");
                if (initData != null)
                {
                    // Import the dataset
                    RawDatasetImporter importer = new RawDatasetImporter(filePath, initData.dimX, initData.dimY, initData.dimZ, initData.format, initData.endianness, initData.bytesToSkip);
                    VolumeDataset dataset = await importer.ImportAsync();
                    // Spawn the object
                    if (dataset != null)
                    {
                        await VolumeObjectFactory.CreateObjectAsync(dataset);
                    }
                }
            }
        }

        private async void OnOpenDICOMDatasetResultAsync(RuntimeFileBrowser.DialogResult result)
        {
            if (!result.cancelled)
            {
                Debug.Log("Async dataset load. Hold on.");

                // We'll only allow one dataset at a time in the runtime GUI (for simplicity)
                DespawnAllDatasets();

                bool recursive = true;

                // Read all files
                IEnumerable<string> fileCandidates = Directory.EnumerateFiles(result.path, "*.*", recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
                    .Where(p => p.EndsWith(".dcm", StringComparison.InvariantCultureIgnoreCase) || p.EndsWith(".dicom", StringComparison.InvariantCultureIgnoreCase) || p.EndsWith(".dicm", StringComparison.InvariantCultureIgnoreCase));

                // Import the dataset
                IImageSequenceImporter importer = ImporterFactory.CreateImageSequenceImporter(ImageSequenceFormat.DICOM);
                IEnumerable<IImageSequenceSeries> seriesList = await importer.LoadSeriesAsync(fileCandidates);
                float numVolumesCreated = 0;
                foreach (IImageSequenceSeries series in seriesList)
                {
                    VolumeDataset dataset = await importer.ImportSeriesAsync(series);
                    // Spawn the object
                    if (dataset != null)
                    {
                        VolumeRenderedObject obj = await VolumeObjectFactory.CreateObjectAsync(dataset);
                        obj.transform.position = new Vector3(numVolumesCreated, 0, 0);
                        numVolumesCreated++;
                    }
                }
            }
        }

        private async void OnOpenNIFTIDatasetResultAsync(RuntimeFileBrowser.DialogResult result)
        {
            if (!result.cancelled)
            {
                IImageFileImporter importer = ImporterFactory.CreateImageFileImporter(ImageFileFormat.NIFTI);
                VolumeDataset dataset = await importer.ImportAsync(result.path);

                if (dataset != null)
                {
                    await VolumeObjectFactory.CreateObjectAsync(dataset);
                }
                else
                {
                    Debug.LogError("Failed to import datset");
                }
            }
        }

        private async void OnOpenNRRDDatasetResultAsync(RuntimeFileBrowser.DialogResult result)
        {
            if (!result.cancelled)
            {
                IImageFileImporter importer = ImporterFactory.CreateImageFileImporter(ImageFileFormat.NRRD);
                VolumeDataset dataset = await importer.ImportAsync(result.path);

                if (dataset != null)
                {
                    await VolumeObjectFactory.CreateObjectAsync(dataset);
                }
                else
                {
                    Debug.LogError("Failed to import datset");
                }
            }
        }

        private void DespawnAllDatasets()
        {
            VolumeRenderedObject[] volobjs = GameObject.FindObjectsOfType<VolumeRenderedObject>();
            foreach(VolumeRenderedObject volobj in volobjs)
            {
                GameObject.Destroy(volobj.gameObject);
            }
        }
    }
}
