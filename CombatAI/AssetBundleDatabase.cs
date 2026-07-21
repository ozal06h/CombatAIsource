using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using Verse;

namespace CombatAI;

[StaticConstructorOnStartup]
public static class AssetBundleDatabase
{
	private static class AssetCache<T> where T : Object
	{
		private static readonly Dictionary<string, T> assetByName = new Dictionary<string, T>();

		public static T Get(string name)
		{
			if (!assetByName.TryGetValue(name, out var asset) || asset == null)
			{
				foreach (AssetBundle bundle in bundles)
				{
					asset = bundle.LoadAsset<T>(name);
					if (asset != null)
					{
						assetByName[name] = asset;
						break;
					}
				}
				if (asset == null)
				{
					Log.Warning("ISMA: Could not load " + typeof(T).Name + " '" + name + "'");
				}
			}
			return asset;
		}
	}

	private static readonly List<AssetBundle> bundles;

	private static string GetCurrentSystemPath
	{
		get
		{
			string pathPart = "";
			if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
			{
				pathPart = "StandaloneOSX";
			}
			else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			{
				pathPart = "StandaloneWindows";
			}
			else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
			{
				pathPart = "StandaloneLinux64";
			}
			return Path.Combine(Finder.Mod.Content.RootDir, "Resources/Bundles/" + pathPart);
		}
	}

	static AssetBundleDatabase()
	{
		bundles = new List<AssetBundle>(10);
		string path = GetCurrentSystemPath;
		if (!Directory.Exists(path))
		{
			Log.Warning("ISMA: " + path + " doesn't exists.");
			return;
		}
		string[] files = Directory.GetFiles(path);
		if (files.NullOrEmpty())
		{
			Log.Warning("ISMA: " + path + " is empty.");
			return;
		}
		string[] files2 = Directory.GetFiles(path);
		foreach (string file in files2)
		{
			string ext = Path.GetExtension(file).ToLowerInvariant();
			if (!(ext == ".manifest") && !(ext == ".meta"))
			{
				AssetBundle bundle = AssetBundle.LoadFromFile(file);
				if (bundle == null)
				{
					Log.Warning("ISMA: Could not load AssetBundle at " + file);
					continue;
				}
				bundles.Add(bundle);
				Log.Message("ISMA: Loaded bundle " + bundle.GetAllAssetNames().ToLineList());
			}
		}
	}

	public static T Get<T>(string name) where T : Object
	{
		return AssetCache<T>.Get(name);
	}
}
