static void (*entrada)(void);
void SetMainCallback(void (*f)(void)) { entrada = f; }
int main(int argc, char **argv) { if (entrada) entrada(); return 0; }
