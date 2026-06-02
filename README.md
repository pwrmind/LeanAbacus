# 🧮 LeanAbacus CLI

A high-performance, arbitrary-precision long arithmetic engine written in C# that models a physical abacus (Soroban) array in memory. It treats any file (binary, text, image, or audio) as a unique coordinate on an infinite binary tree and encodes it into a single, massive decimal number string—and back.

[![License: MIT](https://shields.io)](https://opensource.org)
![.NET Core](https://shields.io)

---

## 💡 How It Works

Traditional arbitrary-precision libraries (like `BigInteger`) store numbers in a binary format, which requires heavy, slow division operations (`/ 10`) to convert the number into human-readable text. 

**LeanAbacus** fundamentally changes this by using a **Byte-per-Spike (BCD-like)** architecture:
1. **The Abacus Structure:** Each element in a `byte[]` array acts as a single physical abacus rod, holding exactly one decimal digit (`0-9`). 
2. **Infinite Binary Tree Pathfinding:** Starting from the root node (`1`), the engine streams a file bit-by-bit. A `0` bit moves to the left child (`Node * 2`), and a `1` bit moves to the right child (`Node * 2 + 1`). 
3. **Instant Text Serialization:** Because the data is already stored in a base-10 rod array, converting a 100,000-digit coordinate into a text string requires **zero mathematical division** and finishes instantly.

---

## 🚀 Key Features

- **True Streaming Architecture:** Processes files via `Stream` byte-by-byte. Memory consumption remains low even when parsing large binary datasets.
- **Dynamic Window Optimization:** Features a dynamic `_lastActiveSpike` tracker. The engine skips trailing zeros, making calculations scale linearly with the actual number size, not the full buffer capacity.
- **Integrity Validation:** Automatically injects and validates an **MD5 checksum** into the output metadata to guarantee 100% data integrity during decode cycles.
- **Pure Low-Level Logic:** Built without relying on standard managed integer wrapper types for arithmetic states.

---

## 🛠️ CLI Usage

The application operates in two primary modes: `encode` and `decode`.

### 1. Encoding a File to a Tree Coordinate
Reads a binary file, calculates its MD5, processes the binary tree nodes, and outputs a text file containing the metadata hash and the massive coordinate string.

```bash
dotnet run -- encode <path_to_input_file> <path_to_output_txt>
```
*Example:*
```bash
dotnet run -- encode photo.png coordinate.txt
```

### 2. Decoding a Coordinate Back to Binary
Parses the massive decimal string, reverses the path up the binary tree to the root (`1`), reconstructs the original bit pattern, and verifies the MD5 checksum.

```bash
dotnet run -- decode <path_to_input_txt> <path_to_restored_file>
```
*Example:*
```bash
dotnet run -- decode coordinate.txt restored_photo.png
```

---

## 📊 Performance Benchmarks (Dynamic Window Example)

When encoding a tiny 67-byte PNG file (536 bits), the engine steps through 536 tree iterations and yields a perfectly accurate **162-digit coordinate**:

```text
=== Encoding Phase ===
-> Input Size: 67 bytes (536 bits)
-> Output Coordinate Length: 162 digits
-> Target String: 345602422931873384416249...75714

=== Decoding Phase ===
-> Decoding complete!
-> Restored File Integrity check: MD5 Match! [OK]
```

---

## 🧱 Project Structure

- `LeanAbacus`: Core class handling low-level byte-array logic (`MultiplyBy2`, `DivideBy2`, `AddOne`, `SubtractOne`).
- `Program`: The main Command Line Interface (CLI) parsing module that wraps streams and handles cryptography.

---

## 📜 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
