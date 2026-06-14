func main() Int {
    var a = 1;
    var b = 2;

    println("a + b = ${a + b}");
    println("${a}-${b}");

    var name = "world";
    println("nested: ${"hello, ${name}!"}");

    return 0;
}
