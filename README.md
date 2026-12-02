# Dividni AI helper 
The Dividni AI Helper is an AI interface application designed for use with the Dividni Architecture developed by the University of Auckland. It is intended to be able to create or complete questions for tests and exams if given a prompt and suitable lecture slides. It is recommended to be used in conjunction with the Dividni exam creation interface created by Ruiqui.

## How to run

### Prerequisites
+ Python 3 (developed and tested using Python 3.15.2).
+ .NET 10 SDK.
+ Gemini Api Key
### Project Setup:

#### Gemini Api Setup
Before running the gemini AI you will need to add your Gemini API key to your environment variables. A guide is provided in googles official documentation https://aistudio.google.com/docs/api-key#set-api-env-var.

#### Python Requirements
This program relies on a Python virtual environment (venv) to run, this is used for the AI connections, since python has a more extensive ecosystem of AI and machine learning tools than C#.

##### Windows
For Windows users this is easy to install as it comes with a premade batch file to create and populate the venv.
1. Ensure that python is available on your PC
2. Open powershell or cmd and navigate to the Honours_Dividni_Ai folder
3. Run ```.\pythonVenvCreatorWin.bat```
4. Wait for the installation to finish.

##### Linux
For Linux you will need to create and populate the Venv yourself
1. Ensure that python is available on your PC
2. Open bash and navigate to the Honours_Dividni_Ai folder
3. Run ```python3 -m venv Backend/venv```*
4. Run ```source Backend/venv/bin/activate```
5. Run ```python -m pip install --upgrade pip```
6. Run ```python -m pip install -r requirements.txt```
7. Wait for the installation to finish.

*If this step fails you may be using a Debian based Linux distribution (such as Ubuntu) that doesn't install the venv package by default, try running ```sudo apt install python3-venv``` re-trying step 3, and continuing from there. 

### Project starting

Once the project has been setup successfully, starting the program is as simple as 
1. Open PowerShell, Command Prompt, or Bash.
2. navigate to the Honours_Dividni_Ai folder
3. run the command ```dotnet run```
