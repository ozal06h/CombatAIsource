using System.Collections.Generic;
using System.IO;
using System.Linq;
using Verse;

namespace CombatAI.Statistics;

public class DataWriter_Path
{
	public struct PathCell
	{
		public float pref;

		public float enRel;

		public float enAbs;

		public float frRel;

		public float frAbs;

		public float dang;

		public float prox;

		public float path;
	}

	private readonly List<PathCell> entries = new List<PathCell>(4092);

	private readonly string filePrefix;

	private readonly string name;

	private readonly string writeDir;

	public int OpCounter { get; private set; }

	private string NextFilePath => Path.Combine(writeDir, $"{filePrefix}_{OpCounter}.bin");

	public DataWriter_Path(string name, string filePrefix)
	{
		this.name = name;
		this.filePrefix = filePrefix;
		string dataPath = Path.Combine(GenFilePaths.ConfigFolderPath, "data");
		if (!Directory.Exists(dataPath))
		{
			Directory.CreateDirectory(dataPath);
		}
		writeDir = Path.Combine(dataPath, name);
		if (!Directory.Exists(writeDir))
		{
			Directory.CreateDirectory(writeDir);
		}
		else
		{
			OpCounter = Directory.GetFiles(writeDir)?.Count((string s) => s.EndsWith(".bin")) ?? 0;
		}
		while (File.Exists(Path.Combine(writeDir, $"{filePrefix}_{OpCounter++}.bin")))
		{
		}
	}

	public void Push(PathCell pathCell)
	{
		entries.Add(pathCell);
	}

	public void Write()
	{
		using (FileStream file = File.OpenWrite(NextFilePath))
		{
			StreamWriter writer = new StreamWriter(file);
			writer.WriteLine("pref,enRel,enAbs,frRel,frAbs,dang,prox,path");
			for (int i = 0; i < entries.Count; i++)
			{
				PathCell cell = entries[i];
				writer.WriteLine($"{cell.pref},{cell.enRel},{cell.enAbs},{cell.frRel},{cell.frAbs},{cell.dang},{cell.prox},{cell.path}");
			}
			writer.Close();
		}
		OpCounter++;
		Clear();
	}

	public void Clear()
	{
		entries.Clear();
	}
}
