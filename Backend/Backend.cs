#pragma warning disable OPENAI001
using Honours_Dividni_AI.Models;
using Microsoft.Extensions.Options;
using System;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Google.GenAI;
using Google.GenAI.Types;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Collections.Generic;
using System.Diagnostics;


namespace Honours_Dividni_AI.Back;

public class Backend : IBackend
{
    private readonly Client _client;
	private readonly AIOptions _options;
    private readonly IWebHostEnvironment _webHost;

    public Backend(IOptions<AIOptions> options, IWebHostEnvironment webHost)
    {
        _options = options.Value;
        // _client = new GoogleAI(_options.ApiKey);
        _client = new Client();
        _webHost = webHost;
    }
    public string test()
    {
        return "0";
    }
    public async Task<string> AskAI(string prompt, string filename, string AIModel)
    {
	    
	    string backendPath = Path.Combine(
		    _webHost.ContentRootPath,
		    "Backend"
	    );

		var MegaPrompt = Path.Combine(backendPath, "Dividni_MegaPrompt.txt");

		string text = System.IO.File.ReadAllText(MegaPrompt);

		// System.Console.WriteLine(_options.Instructions);
		string fullPrompt = text +
                            "Using the Dividni template, create a new question with these instructions:\n" +
        					"\n" +
        					"\n" +
        					"Generate a complete C# method, filling in the template appropriately and following all Dividni rules.\n" +
        					"The client requested one question with the following prompt:\n" +
							prompt;
        
        //Console.WriteLine(fullPrompt);
        
//         var requestBody = new
//         {
//             contents = new[]
//             {
//                 new
//                 {
//                     role = "user",
//                     parts = new[]
//                     {
//                         new { text = _options.Instructions },
//                         new { text = fullPrompt }
//                     }
//                 }
//             }
//         };
//         
//         string json = JsonSerializer.Serialize(requestBody);
//
//         var httpClient = _client; // assume already initialized with API key headers
//
//         var response = await httpClient.PostAsync(
//             "https://generativelanguage.googleapis.com/v1/models/gemini-1.5-pro:generateContent",
//             new StringContent(json, Encoding.UTF8, "application/json")
//         );
//
//         response.EnsureSuccessStatusCode();
//
//         var responseJson = await response.Content.ReadAsStringAsync();
//
// // Deserialize if needed
//         var result = JsonSerializer.Deserialize<JsonElement>(responseJson);
//
// // Extract text
//         string output = result
//             .GetProperty("candidates")[0]
//             .GetProperty("content")
//             .GetProperty("parts")[0]
//             .GetProperty("text")
//             .GetString();

	    string scriptPath = Path.Combine(
		    backendPath,
		    "AIAccess.py"
	    );

	    string pythonPath = Path.Combine(
		    backendPath,
		    "venv",
		    "Scripts",
		    "python.exe"
	    );

	    Console.WriteLine($"Python script: {scriptPath}");
	    Console.WriteLine($"Script exists: {System.IO.File.Exists(scriptPath)}");

	    Console.WriteLine($"Python executable: {pythonPath}");
	    Console.WriteLine($"Python exists: {System.IO.File.Exists(pythonPath)}");

		// Configure Python process
	    ProcessStartInfo start = new ProcessStartInfo
	    {
		    FileName = pythonPath,
		    WorkingDirectory = backendPath,
		    UseShellExecute = false,
		    RedirectStandardInput = true,
		    RedirectStandardOutput = true,
		    RedirectStandardError = true,
		    StandardOutputEncoding = Encoding.UTF8,
		    StandardErrorEncoding = Encoding.UTF8,
		    CreateNoWindow = true
	    };

		start.ArgumentList.Add("-u");
		start.ArgumentList.Add(scriptPath);

		// Create JSON payload
		var payload = new
		{
		    filename = filename,
		    prompt = fullPrompt,
		    model = AIModel
		};

		string json = JsonSerializer.Serialize(payload);

		// Start Python process
		using var process = new Process { StartInfo = start };

		process.Start();

		Console.WriteLine($"Python process ID: {process.Id}");

		// Start reading output BEFORE writing to stdin
		Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
		Task<string> errorTask = process.StandardError.ReadToEndAsync();

		Exception? writeError = null;

		try
		{
		    await process.StandardInput.WriteAsync(json);
		}
		catch (IOException ex)
		{
		    writeError = ex;
		}
		finally
		{
		    // Signal EOF to Python's sys.stdin.read()
		    try
		    {
		        process.StandardInput.Close();
		    }
		    catch (IOException)
		    {
		        // The pipe may already have closed
		    }
		}

		// Wait for Python to finish
		await process.WaitForExitAsync();

		// Retrieve outputs
		string output = await outputTask;
		string errors = await errorTask;

		Console.WriteLine($"Python exit code: {process.ExitCode}");
		Console.WriteLine($"Python stdout: {output}");
		Console.WriteLine($"Python stderr: {errors}");

		// Report failures with Python's actual error message
		if (writeError != null || process.ExitCode != 0)
		{
		    throw new InvalidOperationException(
		        $"Python process failed.\n" +
		        $"Exit code: {process.ExitCode}\n" +
		        $"Python stderr:\n{errors}",
		        writeError
		    );
		}

		return output;
        
    }

	public async Task<QuestionFields> cSharpToJson(string cSharp){
		string trimmedResponse = RemoveCodeFences(cSharp); 
        
        // var folderPath = Path.Combine(_webHost.WebRootPath, "QuestionOutput");
        //
        // if (!Directory.Exists(folderPath))
        // {
        //     Directory.CreateDirectory(folderPath);
        // }
        
        QuestionFields fields = new QuestionFields();

        string QID = FindSubstring(trimmedResponse, "q.Id = ", ";");
        
        fields.QID = (QID[0] == '$') ? QID = QID.Substring(2, QID.Length - 2) : QID.Substring(1, QID.Length - 2);

		fields.QType = FindSubstring(trimmedResponse, "var q = new ", "Question(random, isProof);");
        
        string QStem = FindSubstring(trimmedResponse, "q.Stem = ", ";");
        
        fields.QStem = (QStem[0] == '$') ? QStem = QStem.Substring(2, QStem.Length - 2) : QStem.Substring(1, QStem.Length - 2);

        string correctString = FindSubstring(trimmedResponse, " q.AddCorrects(", ");");
        
        fields.Correct = processQuestions(correctString).ToList();

		string incorrectString = FindSubstring(trimmedResponse, " q.AddIncorrects(", ");");
        
        fields.Incorrect = processQuestions(incorrectString).ToList();

		string randomisedCode = FindSubstring(trimmedResponse, "q.Marks = 1;", "q.Stem");
		
		fields.VariableString = randomisedCode;

		//Console.WriteLine(string.Join("\n", fields.VariableString));

//		Console.WriteLine(string.Join("\n", fields.Incorrect));
        
        return fields;

        string[] processQuestions(string text)
        {
            string newText = text.Replace("\t", "").Replace("   ", "");

            string[] textSplit = newText.Split('\n');

            int newLength = 0;

            for (int i = 0; i < textSplit.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(textSplit[i]))
                {
                    newLength++;
                }
            }

            string[] temp = new String[newLength];
            int index = 0;
            
            for (int i = 0; i < textSplit.Length - 1; i++)
			{
    			if (!string.IsNullOrWhiteSpace(textSplit[i]))
    			{
        			temp[index] = Regex.Replace(textSplit[i], @"//.*", "");
					temp[index] = temp[index].TrimStart();

        			if (string.IsNullOrEmpty(temp[index]))
            			continue;

        			if (temp[index][0] == '$')
        			{
            			temp[index] = temp[index].Length >= 2
                			? temp[index][2..]
                			: "";
        			}
        			else
        			{
            			temp[index] = temp[index][1..];
        			}

        			temp[index] = temp[index].TrimEnd('"', ' ', ',', '\t', '\r');
       				index++;
    			}
			}

            return temp;
        }
        
        string RemoveCodeFences(string text)
        {
            return Regex.Replace(text, @"```[a-zA-Z]*\n?|```", "").Trim();
        }

        string FindSubstring(string text, string start, string end)
        {
            int startIndex = text.IndexOf(start);
            if (startIndex != -1)
            {
                startIndex += start.Length;
                int endIndex = text.IndexOf(end, startIndex);

                if (endIndex != -1)
                {
                    string result = text.Substring(startIndex, endIndex - startIndex);
                    Console.WriteLine(result);
                    return result;
                }
            }
            return "Placeholder";
        }
	}

    public async Task<bool> saveQuestion(HomeViewModel model)
    {
        var folderPath = Path.Combine(_webHost.WebRootPath, "QuestionOutput");
        
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        string file = "using System;\n" +
                "\n" +
                "namespace Utilities.Courses\n" +
                "{\n" +
                "\tpublic partial class QHelper : IQHelper\n" +
                "\t{\n" +
                $"\t\tpublic static QuestionBase {model.Question.QID}(Random random, bool isProof)\n" +
                "\t\t{\n" +
                $"\t\t\tvar q = new {model.Question.QType}Question(random, isProof);\n" +
                "\n" +
                $"\t\t\tq.Id = \"{model.Question.QID}\";\n" +
                "\n" +
                "\t\t\tq.Marks = 1;\n" +
                $"{model.Question.VariableString}" +
                $"\t\t\tq.Stem = \"{model.Question.QStem}\";\n" +
                "\n" +
                "\t\t\tq.AddCorrects(\n";

        file += string.Join(",\n",
            model.Question.Correct.Select(x => $"\t\t\t\t\"{x}\"")
        ) + "\n";
        
        file += "\t\t\t);\n" +
                "\n" +
                "\t\t\tq.AddIncorrects(\n";
        
        file += string.Join(",\n",
            model.Question.Incorrect.Select(x => $"\t\t\t\t\"{x}\"")
        ) + "\n";

        file += "\t\t\t);\n" +
                "\n" +
                "\t\t\treturn q;\n" +
                "\t\t}\n" +
                "\t}\n" +
                "}\n" +
				$"//{model.AIInvolvement}";

        var filePath = Path.Combine(folderPath, $"{model.Question.QID}.cs");

        await System.IO.File.WriteAllTextAsync(filePath, file);
        return true;
    }

	private async Task<string> questionStringify(HomeViewModel model, string prompt)
	{
		prompt += "The prompt provided with the question was: ";
		prompt += (string.IsNullOrWhiteSpace(model.Prompt)) ? "Not Provided\n" : (model.Prompt + "\n");
		prompt += "Question ID: ";
		prompt += (string.IsNullOrWhiteSpace(model.Question.QID)) ? "Not Provided\n" : (model.Question.QID + "\n");
        prompt += "Xyz or Truth: ";
        prompt += (string.IsNullOrWhiteSpace(model.Question.QType)) ? "Not Specified\n" : (model.Question.QType + "\n");
		prompt += "Question Stem: ";
		prompt += (string.IsNullOrWhiteSpace(model.Question.QStem)) ? "Not Provided\n" : (model.Question.QStem + "\n");

		prompt += "Correct Questions: ";
		if (model.Question.Correct.Count == 0)
		{
			prompt += "None Given\n";
		}
		else 
		{
			prompt += string.Join(",\n",
                model.Question.Correct.Select(x =>
        			"\t" + (string.IsNullOrWhiteSpace(x) ? "empty string" : x)
    			)
                ) + "\n";
		}

		prompt += "Incorrect Questions: ";
		if (model.Question.Incorrect.Count == 0) 
		{
			prompt += "None Given";
		}
		else 
		{
			prompt += string.Join(",\n",
            	model.Question.Incorrect.Select(x =>
        			"\t" + (string.IsNullOrWhiteSpace(x) ? "empty string" : x)
    			)
        	);
		}
		return prompt;
	} 

	public async Task<HomeViewModel> completeQuestion(HomeViewModel model)
	{
		string prompt = "This question is partially complete," +
		                " you will be given the values for the fields and required to make decesions for the remaining fields and return the full C# file for the question." +
		                " Ensure the file respects the requirements given to you." +
		                " Also note that the way the program is setup," +
		                " it will always give you the correct number of questions," +
		                " however it is possible that they will be empty," +
		                " these empty strings have been replaced by the phrase \"empty string\" so please replace that phrase whereever you find it in the question field you are expected to fill them.\n";
		
		prompt = await questionStringify(model, prompt);

        
        
		model.Question = await cSharpToJson(await AskAI(prompt, model.File, model.AIModel));
        
        return model;
	}
	
	public async Task<HomeViewModel> CheckAll(HomeViewModel model)
	{
		string prompt = "This question is complete, " +
		                "you will be given the values for the fields and required to check both the correct and incorrect question fields, " +
		                "as well as the stem in order to correct the grammar, " +
		                "punctuation and other language features. " +
		                "You are also required to check for logical problems with the question, " +
		                "such as questions where the answer can be concluded by the other answers instead of known knowledge, " +
		                "or the question itself. " +
		                "For example, if you had a question 'Mount Cook is the tallest mountain in NZ. Which of the following mountains are taller? Mt Everest, Denali or Mt Ruapehu.' " +
		                "You can conclude that the answer is not Mt Ruapehu purely because you know it is in NZ, and as Mt cook is said to be the tallest in NZ Ruapehu can't be taller. " +
		                "However you haven't actually used your knowledge of mountain heights, just location. " +
		                "So if mountain height knowledge is what's being tested this question doesn't fully test it for all the mountains. " +
		                "Please return the full C# file for the question. " +
		                "ensure the file respects the requirements given to you.";
		
		prompt = await questionStringify(model, prompt);

        
        
		model.Question = await cSharpToJson(await AskAI(prompt, model.File, model.AIModel));
        
		return model;
	}
	
	public async Task<HomeViewModel> CheckGrammar(HomeViewModel model)
	{
		string prompt = "This question is complete, " +
		                "you will be given the values for the fields and required to check both the correct and incorrect question fields, " +
		                "as well as the stem in order to correct the grammar, " +
		                "punctuation and other language features. " +
		                "Please return the full C# file for the question. " +
		                "ensure the file respects the requirements given to you.";
		
		prompt = await questionStringify(model, prompt);

        
        
		model.Question = await cSharpToJson(await AskAI(prompt, model.File, model.AIModel));
        
		return model;
	}
	
	public async Task<HomeViewModel> CheckLogic(HomeViewModel model)
	{
		string prompt = "This question is complete, " +
		                "you will be given the values for the fields and required to check both the correct and incorrect question fields, " +
		                "as well as the stem in order to check for logical problems with the question, " +
		                "such as questions where the answer can be concluded by the other answers instead of known knowledge, " +
		                "or the question itself. " +
		                "For example, if you had a question 'Mount Cook is the tallest mountain in NZ. Which of the following mountains are taller? Mt Everest, Denali or Mt Ruapehu.' " +
		                "You can conclude that the answer is not Mt Ruapehu purely because you know it is in NZ, and as Mt cook is said to be the tallest in NZ Ruapehu can't be taller. " +
		                "However you haven't actually used your knowledge of mountain heights, just location. " +
		                "So if mountain height knowledge is what's being tested this question doesn't fully test it for all the mountains. " +
		                "Please return the full C# file for the question. " +
		                "ensure the file respects the requirements given to you.";
		
		prompt = await questionStringify(model, prompt);

        
        
		model.Question = await cSharpToJson(await AskAI(prompt, model.File, model.AIModel));
        
		return model;
	}

	public async Task<bool> DeleteFile(string File)
	{
    	string path = System.IO.Path.Combine(Directory.GetCurrentDirectory(), @"wwwroot\uploads", File);
	if (System.IO.File.Exists(path))
    {
        System.IO.File.Delete(path);
        return true;
    }
    else
    {
        return false;
    }
	}
}