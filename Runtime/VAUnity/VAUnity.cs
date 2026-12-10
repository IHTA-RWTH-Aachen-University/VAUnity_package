using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using VA;
using Debug = UnityEngine.Debug;

namespace VAUnity
{
    /// <summary>
    /// Caller for Scriptable Objects, which Starts VA (VAStarter, optional) and Connect to VA (VAAdapter, compulsory)
    /// handles the connection to VA Server, throw VA
    /// Singleton
    /// </summary>
    /// 
    [DefaultExecutionOrder(-1000)]
    public class VAUnity : MonoBehaviour
    {
        // todo test va is doing what it should do if we switch between scenes
        [Tooltip("optional, Starts VA with a certain Config")]
        public VAStarter vaStarter;

        //public VAStarter vanew = ScriptableObject.CreateInstance<VAStarter>();
        [Tooltip("compulsory, Connect with VA, can be local or on other server")]
        [SerializeField] private VAAdapter vaAdapter;
        
        [Tooltip("Toggle if all Unity Audio Source should be deactivated.")]
        [SerializeField] private bool deactivateUnitySoundOnStart = true;

        private static VANet _va;

        

        /// <summary>
        /// reference to the VANet Object (used for all Communication to VA Server)
        /// </summary>
        public static VANet VA
        {
            get => _va;
            set => _va = value;
        } 

        /// <summary>
        /// Starts VA Server and connect to it.
        /// Check if it is a Singleton
        /// Unity Callback Function, it is called on the beginning (need to be called at first) 
        /// </summary>
        private void Awake()
        {
            if (!vaStarter)
            {
                vaStarter = ScriptableObject.CreateInstance<VAStarter>();
                Debug.Log("Instantiated default vaStarter.");
            }

            if(StartAndConnectVaServer())
            {
                AddProjectPathToVa();
                CheckIfSingleton();
            }
            else
            {
                // Error could not connect.
            }
            
        }
        
        /// <summary>
        /// Unity callback function, Called after Awake
        /// It also adds the Project Path to Unity, if server is on localhost
        /// Deactivates the Unity Audio Sources, if set
        /// </summary>
        void Start()
        {
            
            if (deactivateUnitySoundOnStart)
                DeactivateUnitySound();

        }

        private void OnDisable()
        {

            if (VAUnity.VA == null) return;
            if (vaStarter)
                vaStarter.StopServer();
        }


        /// <summary>
        /// Check if it is really a Singleton
        /// </summary>
        private void CheckIfSingleton()
        {
            var vaUnities = Resources.FindObjectsOfTypeAll<VAUnity>();
            if (vaUnities.Length>1)
                Debug.LogError($"More then one VAUnity in Scene ({SceneManager.GetActiveScene().name}). Delete all except one.");
        }

        public static string SoundDirectory => Path.Combine(Application.streamingAssetsPath, "VASounds");


        /// <summary>
        /// Lists all .wav files in the runtime sound folder (relative paths, ready for VA).
        /// </summary>
        public static string[] GetAvailableSounds()
        {
            if (!Directory.Exists(SoundDirectory)) return new string[0];
            return Directory.GetFiles(SoundDirectory, "*.wav", SearchOption.AllDirectories)
                .Select(p => p.Substring(SoundDirectory.Length + 1))
                .ToArray();
        }

        /// <summary>
        /// Add Asset folder as search path for VA (only works if VA is running on same host PC.
        /// </summary>
        private void AddProjectPathToVa()
        {

            if (!vaAdapter.IsLocalhost)
            {
                Debug.LogWarning("VA server is remote – local search paths are not added.");
                return;
            }

            VA.AddSearchPath(Application.dataPath + "/../");

            // runtime sound folder (editor + build)
            Directory.CreateDirectory(SoundDirectory);
            if (!VA.AddSearchPath(SoundDirectory))
                Debug.LogError("Could not add sound directory to VA search path: " + SoundDirectory);

#if UNITY_EDITOR
            // editor: package files directly
            if (!VA.AddSearchPath(Path.GetFullPath("Packages/com.ihta.vaunity/")))
                if (!VA.AddSearchPath(Path.GetFullPath("Assets/Plugins/vaunity_package/")))
                    VA.AddSearchPath(Path.GetFullPath("Assets/Plugins/com.ihta.vaunity/"));
#else
    // build: copy of the package made by VAServerBuildCopy
    string packageMirror = Path.Combine(Application.streamingAssetsPath, "com.ihta.vaunity");
    if (!VA.AddSearchPath(packageMirror))
        Debug.LogError("Could not add package mirror to VA search path: " + packageMirror);
#endif
        }

        /// <summary>
        /// Starts VA Server and connect to it
        /// </summary>
        private bool StartAndConnectVaServer()
        {
            if (vaStarter != null)
            {  
                vaStarter.Init();
                vaStarter.WaitUntilRunning(3f); // increase if VAServer needs longer to load
            }

            _va = vaAdapter.Init();
            if(_va != null)
            {
                return true;
            }
            return false;
        }

        /// <summary>
        /// deactivate all Audio Sources in Unity, because we want to use VA
        /// </summary>
        private void DeactivateUnitySound()
        {
            AudioSource[] audioSources = FindObjectsOfType(typeof(AudioSource)) as AudioSource[];
            foreach (AudioSource audioSource in audioSources)
            {
                audioSource.enabled = false;
            }

            AudioListener[] audioListeners = FindObjectsOfType(typeof(AudioListener)) as AudioListener[];
            foreach (AudioListener audioListener in audioListeners)
            {
                audioListener.enabled = false;
            }
        }
    }
}
