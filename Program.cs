using System.Security.Cryptography;
using System.Text;

namespace SoftwareAbacus
{
    public class LeanAbacus
    {
        private readonly byte[] _spikes;
        private int _lastActiveSpike;

        public LeanAbacus(int size)
        {
            _spikes = new byte[size];
            _spikes[0] = 1; // Корень дерева = 1
            _lastActiveSpike = 0;
        }

        public void MultiplyBy2()
        {
            int carry = 0;
            for (int i = 0; i <= _lastActiveSpike; i++)
            {
                int val = _spikes[i] * 2 + carry;
                _spikes[i] = (byte)(val % 10);
                carry = val / 10;
            }

            if (carry > 0)
            {
                _lastActiveSpike++;
                if (_lastActiveSpike >= _spikes.Length) 
                    throw new OverflowException("Абакус переполнен! Файл слишком большой для текущего буфера.");
                
                _spikes[_lastActiveSpike] = (byte)carry;
            }
        }

        public void AddOne(int spikeIndex = 0)
        {
            if (spikeIndex >= _spikes.Length) 
                throw new OverflowException("Абакус переполнен при сложении!");

            if (_spikes[spikeIndex] < 9)
            {
                _spikes[spikeIndex]++;
                if (spikeIndex > _lastActiveSpike) _lastActiveSpike = spikeIndex;
            }
            else
            {
                _spikes[spikeIndex] = 0;
                AddOne(spikeIndex + 1);
            }
        }

        public void ProcessFileStream(Stream stream)
        {
            int b;
            while ((b = stream.ReadByte()) != -1)
            {
                for (int bitIndex = 7; bitIndex >= 0; bitIndex--)
                {
                    MultiplyBy2();
                    if (((b >> bitIndex) & 1) == 1) AddOne();
                }
            }
        }

        public bool IsRoot() => _lastActiveSpike == 0 && _spikes[0] == 1;

        public void SubtractOne(int spikeIndex = 0)
        {
            if (spikeIndex >= _spikes.Length) return;

            if (_spikes[spikeIndex] > 0)
            {
                _spikes[spikeIndex]--;
                if (spikeIndex == _lastActiveSpike && _spikes[spikeIndex] == 0 && _lastActiveSpike > 0)
                {
                    _lastActiveSpike--;
                }
            }
            else
            {
                _spikes[spikeIndex] = 9;
                SubtractOne(spikeIndex + 1);
            }
        }

        public void DivideBy2()
        {
            int remainder = 0;
            for (int i = _lastActiveSpike; i >= 0; i--)
            {
                int current = _spikes[i] + remainder * 10;
                _spikes[i] = (byte)(current / 2);
                remainder = current % 2;
            }

            if (_spikes[_lastActiveSpike] == 0 && _lastActiveSpike > 0)
            {
                _lastActiveSpike--;
            }
        }

        public void Parse(string numberStr)
        {
            Array.Clear(_spikes, 0, _spikes.Length);
            int len = numberStr.Length;
            for (int i = 0; i < len; i++)
            {
                _spikes[i] = (byte)(numberStr[len - 1 - i] - '0');
            }
            _lastActiveSpike = len - 1;
        }

        public void DecodeToStream(Stream outStream)
        {
            var bitsList = new System.Collections.Generic.List<bool>();

            while (!IsRoot())
            {
                if (_spikes[0] % 2 != 0)
                {
                    bitsList.Add(true);
                    SubtractOne();
                }
                else
                {
                    bitsList.Add(false);
                }
                DivideBy2();
            }

            bitsList.Reverse();

            byte currentByte = 0;
            int bitCount = 0;

            foreach (bool bit in bitsList)
            {
                currentByte <<= 1;
                if (bit) currentByte |= 1;
                bitCount++;

                if (bitCount == 8)
                {
                    outStream.WriteByte(currentByte);
                    currentByte = 0;
                    bitCount = 0;
                }
            }
        }

        public string ToDisplayString()
        {
            StringBuilder sb = new StringBuilder();
            for (int i = _lastActiveSpike; i >= 0; i--) sb.Append(_spikes[i]);
            return sb.Length == 0 ? "0" : sb.ToString();
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            if (args.Length < 3)
            {
                PrintHelp();
                return;
            }

            string mode = args[0].ToLower();
            string inputPath = args[1];
            string outputPath = args[2];

            try
            {
                if (mode == "encode")
                {
                    ExecuteEncode(inputPath, outputPath);
                }
                else if (mode == "decode")
                {
                    ExecuteDecode(inputPath, outputPath);
                }
                else
                {
                    Console.WriteLine($"Ошибка: неизвестный режим '{mode}'");
                    PrintHelp();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[КРИТИЧЕСКАЯ ОШИБКА]: {ex.Message}");
            }
        }

        private static void ExecuteEncode(string inputFilePath, string outputTxtPath)
        {
            if (!File.Exists(inputFilePath)) throw new FileNotFoundException("Входной файл не найден", inputFilePath);

            Console.WriteLine($"[1/4] Расчет контрольной суммы исходного файла...");
            string originalHash = GetFileMD5(inputFilePath);
            long fileLength = new FileInfo(inputFilePath).Length;
            Console.WriteLine($"-> Хэш MD5: {originalHash}");
            Console.WriteLine($"-> Размер файла: {fileLength} байт ({fileLength * 8} бит)");

            // Задаем размер абакуса: на 1 байт файла приходится ~2.41 десятичных знака. Прибавим запас.
            int abacusSize = (int)(fileLength * 3) + 100;
            LeanAbacus abacus = new LeanAbacus(abacusSize);

            Console.WriteLine($"[2/4] Инициализирован абакус на {abacusSize} спиц.");
            Console.WriteLine($"[3/4] Кодирование файла по бинарному дереву (потоковое чтение)...");
            
            using (FileStream fs = File.OpenRead(inputFilePath))
            {
                abacus.ProcessFileStream(fs);
            }

            Console.WriteLine($"[4/4] Сборка числа и запись в текстовый файл...");
            string coordinateNumber = abacus.ToDisplayString();
            
            // В начало файла запишем хэш для последующей проверки при декодировании, а через перенос строки - само число
            File.WriteAllText(outputTxtPath, $"{originalHash}\n{coordinateNumber}");
            
            Console.WriteLine($"\nУСПЕШНО КОДИРОВАНО!");
            Console.WriteLine($"Длина получившейся числовой координаты: {coordinateNumber.Length} знаков.");
            Console.WriteLine($"Результат сохранен в: {outputTxtPath}");
        }

        private static void ExecuteDecode(string inputTxtPath, string outputFilePath)
        {
            if (!File.Exists(inputTxtPath)) throw new FileNotFoundException("Текстовый файл с координатой не найден", inputTxtPath);

            Console.WriteLine($"[1/3] Чтение текстовых данных и извлечение метаданных...");
            string[] fileLines = File.ReadAllLines(inputTxtPath);
            if (fileLines.Length < 2) throw new FormatException("Неверный формат файла координаты. Ожидался Хэш + Число.");

            string expectedHash = fileLines[0].Trim();
            string hugeNumberStr = fileLines[1].Trim();

            // Создаем абакус под размер строки
            LeanAbacus abacus = new LeanAbacus(hugeNumberStr.Length + 50);
            abacus.Parse(hugeNumberStr);

            Console.WriteLine($"-> Ожидаемый MD5 хэш: {expectedHash}");
            Console.WriteLine($"-> Длина координаты: {hugeNumberStr.Length} цифр.");

            Console.WriteLine($"[2/3] Декодирование (размотка дерева вверх)...");
            using (FileStream fs = File.Create(outputFilePath))
            {
                abacus.DecodeToStream(fs);
            }

            Console.WriteLine($"[3/3] Проверка целостности восстановленного файла...");
            string restoredHash = GetFileMD5(outputFilePath);
            Console.WriteLine($"-> Фактический MD5 хэш: {restoredHash}");

            if (expectedHash.Equals(restoredHash, StringComparison.OrdinalIgnoreCase))
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("\n[ОК] СОВПАДЕНИЕ ХЭШЕЙ! Файл восстановлен в идеальном состоянии, без потерь.");
                Console.ResetColor();
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\n[ОШИБКА] ВНИМАНИЕ: Хэш-суммы не совпадают! Файл поврежден.");
                Console.ResetColor();
            }
        }

        private static string GetFileMD5(string filePath)
        {
            using (var md5 = MD5.Create())
            {
                using (var stream = File.OpenRead(filePath))
                {
                    byte[] hashBytes = md5.ComputeHash(stream);
                    return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
                }
            }
        }

        private static void PrintHelp()
        {
            Console.WriteLine("Использование утилиты LeanAbacus CLI:");
            Console.WriteLine("  Кодирование: abacus.exe encode <путь_к_файлу> <выходной_текстовый_файл>");
			Console.WriteLine("  Декодирование: abacus.exe decode <входной_текстовый_файл> <путь_для_восстановления>");
			Console.WriteLine("\nПример:");Console.WriteLine("  abacus.exe encode photo.jpg coordinate.txt");
			Console.WriteLine("  abacus.exe decode coordinate.txt restored_photo.jpg");
		}
	}
}